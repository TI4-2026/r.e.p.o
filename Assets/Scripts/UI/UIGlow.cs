using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
#endif

/// <summary>
/// Glow + bloom LOCAL para elementos de UI (Texto TMP, Painel, Botão, Image, RawImage).
/// Não usa Volume / pós-processamento, então não afeta a cena nem outros elementos.
///
/// - Texto TMP: desenha as letras num RenderTexture, borra e soma como luz (halo largo).
///   Opcionalmente usa o Glow nativo do TMP (useNativeTmpGlow).
/// - Image / Painel / Botão / RawImage: usa a silhueta (alpha) do sprite.
///
/// O halo é um filho escondido "UIGlow_Halo". Posição, tamanho e escala dele podem ser
/// ajustados à mão em "Ajuste manual do halo".
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[AddComponentMenu("UI/UI Glow")]
public class UIGlow : MonoBehaviour
{
    const string HaloName = "UIGlow_Halo";

    [Header("Cor do elemento")]
    [Tooltip("Se ligado, o script pinta o texto ou a imagem com a cor abaixo, mantendo o alpha.")]
    public bool controlElementColor = true;
    public Color elementColor = new Color(0.85f, 1f, 1f, 1f);

    [Header("Glow")]
    [ColorUsage(false, true)] public Color glowColor = new Color(0.25f, 0.95f, 1f, 1f);
    [Min(0f)] public float glowIntensity = 4f;
    [Tooltip("Raio do glow em unidades de UI.")]
    [Min(0f)] public float glowSize = 24f;
    [Tooltip("Maior = halo mais concentrado perto do elemento. Menor = mais espalhado.")]
    [Range(0.25f, 4f)] public float glowFalloff = 1f;

    [Header("Texto TMP")]
    [Tooltip("Desligado: o texto ganha o mesmo halo de luz borrado das imagens, sem limite de padding. Ligado: usa o Glow nativo do shader TMP, limitado pelo padding da fonte.")]
    public bool useNativeTmpGlow = false;
    [Tooltip("Só no modo nativo: brilho que entra pela borda das letras.")]
    [Range(0f, 1f)] public float textGlowInner = 0.4f;
    [Tooltip("Só no modo nativo: empurra o glow para fora.")]
    [Range(-1f, 1f)] public float textGlowOffset = 0.15f;

    [Header("Bloom")]
    [Min(0f)] public float bloomIntensity = 2f;
    [Min(0f)] public float bloomSize = 80f;
    [Tooltip("Quanto o centro 'estoura' para branco quando a luz passa de 1.")]
    [Range(0f, 1f)] public float whiteHot = 0.35f;

    [Header("Ajuste manual do halo")]
    [Tooltip("Move o halo inteiro, em unidades de UI. X para a direita, Y para cima.")]
    public Vector2 haloOffset = Vector2.zero;
    [Tooltip("Soma ou tira largura e altura do halo, em unidades de UI. Valores negativos encolhem. Ex.: X = -40 deixa o halo 40 mais estreito.")]
    public Vector2 haloSizeAdjust = Vector2.zero;
    [Tooltip("Multiplica a largura e a altura do halo a partir do centro dele. 1 = normal.")]
    public Vector2 haloScale = Vector2.one;

    [Header("Qualidade")]
    [Tooltip("Texels por unidade de UI. Menor = mais leve e mais suave.")]
    [Range(0.1f, 1f)] public float quality = 0.5f;
    [Range(1, 4)] public int blurIterations = 2;
    [SerializeField] int maxTextureSize = 512;

    [Header("Shaders")]
    [SerializeField] Shader blurShader;
    [SerializeField] Shader displayShader;

    static readonly int IdColor = Shader.PropertyToID("_GlowColor");
    static readonly int IdIntensity = Shader.PropertyToID("_Intensity");
    static readonly int IdBloomIntensity = Shader.PropertyToID("_BloomIntensity");
    static readonly int IdFalloff = Shader.PropertyToID("_Falloff");
    static readonly int IdWhiteHot = Shader.PropertyToID("_WhiteHot");
    static readonly int IdBloomTex = Shader.PropertyToID("_BloomTex");
    static readonly int IdSrcRect = Shader.PropertyToID("_SrcRect");
    static readonly int IdDstRect = Shader.PropertyToID("_DstRect");
    static readonly int IdDir = Shader.PropertyToID("_Dir");

    RectTransform _rt;
    Graphic _graphic;
    TMP_Text _tmp;
    Material _tmpMat;
    bool _tmpTouched;
    int _tmpSignature = int.MinValue;

    GameObject _haloGO;
    RawImage _halo;
    Material _blurMat;
    Material _displayMat;
    RenderTexture _rtTight;
    RenderTexture _rtWide;
    float _pad; // margem (em unidades de UI) usada na última reconstrução da textura
    int _signature = int.MinValue;
    bool _dirty = true;

    // ------------------------------------------------------------------ API

    /// <summary>Força reconstrução (use se trocar sprite/tamanho por script).</summary>
    public void MarkDirty() => _dirty = true;

    /// <summary>Zera posição, tamanho e escala manuais do halo.</summary>
    [ContextMenu("Resetar ajuste manual do halo")]
    public void ResetHaloAdjust()
    {
        haloOffset = Vector2.zero;
        haloSizeAdjust = Vector2.zero;
        haloScale = Vector2.one;
        ApplyHaloTransform();
    }

    // ------------------------------------------------------------ Unity msgs

    void OnEnable()
    {
        CacheRefs();
        AssignShaders();
        _dirty = true;
        Refresh();
    }

    void OnDisable() => Cleanup();

    void Reset() => AssignShaders();

    void OnValidate()
    {
        AssignShaders();
        _dirty = true;
#if UNITY_EDITOR
        // Não dá para criar objetos dentro do OnValidate, então adia.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled) Refresh();
        };
#endif
    }

    void LateUpdate() => Refresh();

    // ------------------------------------------------------------------ Core

    void CacheRefs()
    {
        _rt = transform as RectTransform;
        _graphic = GetComponent<Graphic>();
        _tmp = _graphic as TMP_Text;
    }

    void AssignShaders()
    {
        if (blurShader == null) blurShader = Shader.Find("Hidden/UIGlow/Blur");
        if (displayShader == null) displayShader = Shader.Find("UI/GlowAdditive");
    }

    void Refresh()
    {
        if (_rt == null) CacheRefs();
        if (_rt == null) return;

        if (controlElementColor && _graphic != null)
        {
            Color c = elementColor;
            c.a = _graphic.color.a; // preserva o alpha (fade do menu)
            if (_graphic.color != c) _graphic.color = c;
        }

        if (_tmp != null && useNativeTmpGlow)
        {
            if (_haloGO != null && _haloGO.activeSelf) _haloGO.SetActive(false);
            ApplyText();
        }
        else
        {
            if (_tmp != null && _dirty) ClearNativeTmpEffects();
            ApplyHalo();
        }
    }

    // Remove Glow/Underlay que ficaram numa instância de material deste texto (de usos anteriores).
    void ClearNativeTmpEffects()
    {
        Material sm = _tmp.fontSharedMaterial;
        if (sm == null || !sm.name.EndsWith("(Instance)")) return;

        bool had = sm.IsKeywordEnabled("GLOW_ON") || sm.IsKeywordEnabled("UNDERLAY_ON");
        if (!had) return;

        sm.DisableKeyword("GLOW_ON");
        sm.DisableKeyword("UNDERLAY_ON");
        _tmp.UpdateMeshPadding();
        _tmp.SetVerticesDirty();
    }

    float CanvasScale()
    {
        Canvas c = _graphic != null ? _graphic.canvas : GetComponentInParent<Canvas>();
        return c != null ? Mathf.Max(0.01f, c.scaleFactor) : 1f;
    }

    // ------------------------------------------------------------ TextMeshPro (modo nativo)

    Material GetTmpMaterial()
    {
        if (_tmpMat == null || _tmp.fontSharedMaterial != _tmpMat)
            _tmpMat = _tmp.fontMaterial; // cria instância só deste texto
        return _tmpMat;
    }

    static void SetKeyword(Material m, string keyword, bool on)
    {
        if (on) m.EnableKeyword(keyword);
        else m.DisableKeyword(keyword);
    }

    void ApplyText()
    {
        Material m = GetTmpMaterial();
        if (m == null) return;

        // O shader "Mobile/Distance Field" não tem Glow.
        if (!m.HasProperty("_GlowColor"))
        {
            if (_dirty)
                Debug.LogWarning("UIGlow: o material do texto não tem Glow. Use o shader 'TextMeshPro/Distance Field'.", this);
            _dirty = false;
            return;
        }

        _tmpTouched = true;
        Color c = glowColor;

        bool glowOn = glowIntensity > 0f && glowSize > 0f;
        SetKeyword(m, "GLOW_ON", glowOn);
        if (glowOn)
        {
            float g = glowIntensity;
            m.SetColor("_GlowColor", new Color(c.r * g, c.g * g, c.b * g, 1f));
            m.SetFloat("_GlowOffset", textGlowOffset);
            m.SetFloat("_GlowInner", textGlowInner);
            m.SetFloat("_GlowOuter", Mathf.Clamp01(glowSize / 32f));
            m.SetFloat("_GlowPower", Mathf.Clamp01(1f / glowFalloff));
        }

        // Bloom do texto = Underlay centralizado (sem offset) e bem suave.
        bool bloomOn = bloomIntensity > 0f && bloomSize > 0f && m.HasProperty("_UnderlayColor");
        SetKeyword(m, "UNDERLAY_ON", bloomOn);
        if (bloomOn)
        {
            m.DisableKeyword("UNDERLAY_INNER");
            float b = bloomIntensity;
            float boost = Mathf.Max(1f, b);
            m.SetColor("_UnderlayColor", new Color(c.r * boost, c.g * boost, c.b * boost, Mathf.Clamp01(b)));
            m.SetFloat("_UnderlayOffsetX", 0f);
            m.SetFloat("_UnderlayOffsetY", 0f);
            m.SetFloat("_UnderlayDilate", Mathf.Clamp01(bloomSize / 100f));
            m.SetFloat("_UnderlaySoftness", Mathf.Clamp01(bloomSize / 50f));
        }

        // O TMP precisa recalcular o padding do mesh para o glow não ser cortado no quad do glifo.
        int sig = System.HashCode.Combine(glowOn, bloomOn, Mathf.RoundToInt(glowSize), Mathf.RoundToInt(bloomSize));
        if (_dirty || sig != _tmpSignature)
        {
            _tmpSignature = sig;
            _tmp.UpdateMeshPadding();
            _tmp.SetVerticesDirty();
        }
        _dirty = false;
    }

    // ------------------------------------------------- Halo (texto, Image, Painel, Botão)

    void ApplyHalo()
    {
        if (blurShader == null || displayShader == null)
        {
            AssignShaders();
            if (blurShader == null || displayShader == null) return;
        }

        Rect r = _rt.rect;
        if (r.width < 1f || r.height < 1f)
        {
            if (_haloGO != null) _haloGO.SetActive(false);
            return;
        }

        int sig = ComputeSignature(r);
        if (_dirty || sig != _signature || _halo == null || _rtTight == null)
        {
            Rebuild(r);
            _signature = sig;
            _dirty = false;
        }

        ApplyHaloTransform();
        UpdateHaloMaterial();
    }

    int ComputeSignature(Rect r)
    {
        var h = new System.HashCode();
        // Tamanho quantizado: pequenas animações de tamanho não reconstroem a textura.
        h.Add(Mathf.RoundToInt(r.width / 16f));
        h.Add(Mathf.RoundToInt(r.height / 16f));
        h.Add(glowSize);
        h.Add(bloomSize);
        h.Add(bloomIntensity > 0f);
        h.Add(quality);
        h.Add(blurIterations);
        h.Add(maxTextureSize);
        h.Add(Mathf.RoundToInt(CanvasScale() * 4f));

        if (_tmp != null)
        {
            h.Add(_tmp.text);
            h.Add(_tmp.fontSize);
            h.Add(_tmp.font);
            h.Add(_tmp.color.a > 0.01f); // reconstrói quando o texto deixa de estar invisível
        }
        else if (_graphic is Image img)
        {
            h.Add(img.sprite);
            h.Add(img.preserveAspect);
        }
        else if (_graphic is RawImage raw)
        {
            h.Add(raw.texture);
            h.Add(raw.uvRect);
        }
        return h.ToHashCode();
    }

    void GetSource(Rect r, out Texture tex, out Vector4 srcRect, out Vector2 drawn)
    {
        tex = Texture2D.whiteTexture; // sem sprite = retângulo cheio
        srcRect = new Vector4(0f, 0f, 1f, 1f);
        drawn = Vector2.one;

        if (_graphic is Image img && img.sprite != null)
        {
            Sprite s = img.sprite;
            Texture t = s.texture;
            Rect tr = s.textureRect;
            if (t != null && tr.width > 0f && tr.height > 0f)
            {
                tex = t;
                srcRect = new Vector4(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height);

                if (img.preserveAspect)
                {
                    float sAR = tr.width / tr.height;
                    float rAR = r.width / r.height;
                    if (sAR > rAR) drawn.y = rAR / sAR;
                    else drawn.x = sAR / rAR;
                }
            }
        }
        else if (_graphic is RawImage raw && raw.texture != null)
        {
            tex = raw.texture;
            Rect uv = raw.uvRect;
            srcRect = new Vector4(uv.x, uv.y, uv.width, uv.height);
        }
    }

    void Rebuild(Rect r)
    {
        ReleaseTextures();
        EnsureMaterials();
        EnsureHalo();

        float pad = Mathf.Max(glowSize, bloomSize);
        _pad = pad;
        float totalW = r.width + 2f * pad;
        float totalH = r.height + 2f * pad;

        float tpu = Mathf.Max(0.05f, quality * CanvasScale());
        tpu = Mathf.Min(tpu, maxTextureSize / Mathf.Max(totalW, totalH));

        int w = Mathf.Clamp(Mathf.CeilToInt(totalW * tpu), 4, maxTextureSize);
        int h = Mathf.Clamp(Mathf.CeilToInt(totalH * tpu), 4, maxTextureSize);
        float texelsPerUnit = w / totalW;

        GetSource(r, out Texture tex, out Vector4 srcRect, out Vector2 drawn);

        // Região do RT onde o elemento fica (centralizada se preserveAspect).
        var dst = new Vector4(
            (pad + r.width * (1f - drawn.x) * 0.5f) / totalW,
            (pad + r.height * (1f - drawn.y) * 0.5f) / totalH,
            r.width * drawn.x / totalW,
            r.height * drawn.y / totalH);

        _rtTight = NewRT(w, h);
        bool useBloom = bloomIntensity > 0f && bloomSize > 0f;
        _rtWide = useBloom ? NewRT(w, h) : _rtTight;

        RenderTexture prev = RenderTexture.active;

        if (_tmp != null)
        {
            RenderTextSilhouette(_rtTight, r, pad, totalW, totalH);
        }
        else
        {
            _blurMat.SetVector(IdSrcRect, srcRect);
            _blurMat.SetVector(IdDstRect, dst);
            Graphics.Blit(tex, _rtTight, _blurMat, 0);
        }
        if (useBloom) Graphics.Blit(_rtTight, _rtWide); // cópia da silhueta, borrada depois com raio maior

        Blur(_rtTight, glowSize * texelsPerUnit);
        if (useBloom) Blur(_rtWide, bloomSize * texelsPerUnit);

        RenderTexture.active = prev;

        var ht = (RectTransform)_haloGO.transform;
        ht.anchorMin = Vector2.zero;
        ht.anchorMax = Vector2.one;
        ht.pivot = new Vector2(0.5f, 0.5f);
        ht.localRotation = Quaternion.identity;

        _halo.texture = _rtTight;
        _displayMat.SetTexture(IdBloomTex, _rtWide);
        _halo.material = _displayMat;
        _halo.SetMaterialDirty();

        ApplyHaloTransform();
    }

    // Posição / tamanho / escala do halo. Vale na hora, sem reconstruir a textura.
    void ApplyHaloTransform()
    {
        if (_haloGO == null) return;

        var ht = (RectTransform)_haloGO.transform;
        Vector2 half = haloSizeAdjust * 0.5f;
        Vector2 min = new Vector2(-_pad, -_pad) - half + haloOffset;
        Vector2 max = new Vector2(_pad, _pad) + half + haloOffset;
        var scale = new Vector3(Mathf.Max(0.01f, haloScale.x), Mathf.Max(0.01f, haloScale.y), 1f);

        if (ht.offsetMin != min) ht.offsetMin = min;
        if (ht.offsetMax != max) ht.offsetMax = max;
        if (ht.localScale != scale) ht.localScale = scale;
    }

    // Desenha o mesh do texto TMP (com o próprio shader SDF) no RT. Só o alpha importa.
    // Região do RT = rect do texto + margem, em espaço local do RectTransform.
    void RenderTextSilhouette(RenderTexture rt, Rect r, float pad, float totalW, float totalH)
    {
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(false, true, Color.clear);

        _tmp.ForceMeshUpdate(); // garante que o mesh já está gerado
        TMP_MeshInfo[] infos = _tmp.textInfo != null ? _tmp.textInfo.meshInfo : null;

        if (infos != null && infos.Length > 0 && infos[0].mesh != null && infos[0].mesh.vertexCount > 0
            && _tmp.fontSharedMaterial != null)
        {
            // Cópia do material só para a silhueta, sem glow/underlay (não mexe no material do texto).
            var mat = new Material(_tmp.fontSharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
            mat.DisableKeyword("GLOW_ON");
            mat.DisableKeyword("UNDERLAY_ON");

            // local do texto -> 0..1 do RT
            Matrix4x4 m =
                Matrix4x4.Scale(new Vector3(1f / totalW, 1f / totalH, 1f)) *
                Matrix4x4.Translate(new Vector3(-(r.xMin - pad), -(r.yMin - pad), 0f));

            GL.PushMatrix();
            GL.LoadOrtho();
            mat.SetPass(0);
            Graphics.DrawMeshNow(infos[0].mesh, m);
            GL.PopMatrix();

            Kill(mat);
        }

        RenderTexture.active = prev;
    }

    void Blur(RenderTexture rt, float radiusTexels)
    {
        if (radiusTexels < 0.5f) return;

        RenderTexture tmp = RenderTexture.GetTemporary(rt.descriptor);
        int iterations = Mathf.Max(1, blurIterations);
        // sigma total ~ metade do raio; cada iteração soma variância.
        float step = radiusTexels * 0.25f / Mathf.Sqrt(iterations);

        for (int i = 0; i < iterations; i++)
        {
            _blurMat.SetVector(IdDir, new Vector4(step / rt.width, 0f, 0f, 0f));
            Graphics.Blit(rt, tmp, _blurMat, 1);
            _blurMat.SetVector(IdDir, new Vector4(0f, step / rt.height, 0f, 0f));
            Graphics.Blit(tmp, rt, _blurMat, 1);
        }
        RenderTexture.ReleaseTemporary(tmp);
    }

    void UpdateHaloMaterial()
    {
        if (_halo == null || _displayMat == null) return;

        _displayMat.SetColor(IdColor, glowColor);
        _displayMat.SetFloat(IdIntensity, glowIntensity);
        _displayMat.SetFloat(IdBloomIntensity, bloomIntensity);
        _displayMat.SetFloat(IdFalloff, glowFalloff);
        _displayMat.SetFloat(IdWhiteHot, whiteHot);

        // Acompanha o fade/alpha do elemento e o enabled do Graphic.
        float a = _graphic != null ? _graphic.color.a : 1f;
        _halo.color = new Color(1f, 1f, 1f, a);

        bool visible = _graphic == null || _graphic.enabled;
        if (_haloGO.activeSelf != visible) _haloGO.SetActive(visible);

        // Em hierarquias com Mask/RectMask2D o Canvas usa um clone do material.
        _halo.SetMaterialDirty();
    }

    // ----------------------------------------------------------- Helpers/cleanup

    void EnsureMaterials()
    {
        if (_blurMat == null)
            _blurMat = new Material(blurShader) { hideFlags = HideFlags.HideAndDontSave };
        if (_displayMat == null)
            _displayMat = new Material(displayShader) { hideFlags = HideFlags.HideAndDontSave };
    }

    void EnsureHalo()
    {
        if (_haloGO != null) return;

        // Remove sobras (ex.: depois de recompilar scripts).
        Transform old = _rt.Find(HaloName);
        if (old != null) Kill(old.gameObject);

        _haloGO = new GameObject(HaloName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(LayoutElement));
        _haloGO.hideFlags = HideFlags.DontSaveInEditor | HideFlags.HideInHierarchy;
        _haloGO.layer = gameObject.layer; // importante: a câmera da UI precisa enxergar essa layer
        _haloGO.transform.SetParent(_rt, false);
        _haloGO.transform.SetAsFirstSibling(); // desenha logo depois do elemento, antes dos outros filhos

        _haloGO.GetComponent<LayoutElement>().ignoreLayout = true;

        _halo = _haloGO.GetComponent<RawImage>();
        _halo.raycastTarget = false;
        _halo.color = Color.white;
    }

    static RenderTexture NewRT(int w, int h)
    {
        var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
        {
            hideFlags = HideFlags.HideAndDontSave,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        rt.Create();
        return rt;
    }

    void ReleaseTextures()
    {
        if (_halo != null) _halo.texture = null;

        if (_rtWide != null && _rtWide != _rtTight)
        {
            _rtWide.Release();
            Kill(_rtWide);
        }
        if (_rtTight != null)
        {
            _rtTight.Release();
            Kill(_rtTight);
        }
        _rtTight = null;
        _rtWide = null;
    }

    void Cleanup()
    {
        // Texto: desliga o glow/underlay da instância de material deste texto.
        if (_tmp != null && _tmpTouched && _tmpMat != null)
        {
            _tmpMat.DisableKeyword("GLOW_ON");
            _tmpMat.DisableKeyword("UNDERLAY_ON");
            _tmp.UpdateMeshPadding();
            _tmp.SetVerticesDirty();
        }
        _tmpTouched = false;
        _tmpSignature = int.MinValue;

        // Halo
        ReleaseTextures();
        if (_haloGO != null) Kill(_haloGO);
        _haloGO = null;
        _halo = null;
        if (_blurMat != null) Kill(_blurMat);
        if (_displayMat != null) Kill(_displayMat);
        _blurMat = null;
        _displayMat = null;
        _signature = int.MinValue;
    }

    static void Kill(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o);
        else DestroyImmediate(o);
    }
}

#if UNITY_EDITOR
// Inspector em PT-BR. Só troca o texto exibido (os nomes dos campos não mudam),
// então nenhum valor já configurado na cena se perde. Termos como Glow, Bloom,
// Halo e Falloff ficam como são.
[CustomEditor(typeof(UIGlow))]
[CanEditMultipleObjects]
class UIGlowInspector : Editor
{
    static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        // Cor do elemento
        { "controlElementColor", "Controlar Cor do Elemento" },
        { "elementColor", "Cor do Elemento" },

        // Glow
        { "glowColor", "Cor do Glow" },
        { "glowIntensity", "Intensidade do Glow" },
        { "glowSize", "Tamanho do Glow" },
        { "glowFalloff", "Atenuação do Glow" },

        // Texto TMP
        { "useNativeTmpGlow", "Usar Glow Nativo do TMP" },
        { "textGlowInner", "Glow Interno do Texto" },
        { "textGlowOffset", "Deslocamento do Glow do Texto" },

        // Bloom
        { "bloomIntensity", "Intensidade do Bloom" },
        { "bloomSize", "Tamanho do Bloom" },
        { "whiteHot", "Branco no Centro" },

        // Ajuste manual do halo
        { "haloOffset", "Posição do Halo" },
        { "haloSizeAdjust", "Ajuste de Tamanho do Halo" },
        { "haloScale", "Escala do Halo" },

        // Qualidade
        { "quality", "Qualidade" },
        { "blurIterations", "Iterações do Blur" },
        { "maxTextureSize", "Tamanho Máximo da Textura" },

        // Shaders
        { "blurShader", "Shader do Blur" },
        { "displayShader", "Shader de Exibição" },
    };

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty it = serializedObject.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter))
        {
            enter = false;

            if (it.propertyPath == "m_Script")
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.PropertyField(it, new GUIContent("Script"));
                continue;
            }

            if (Labels.TryGetValue(it.name, out string label))
                EditorGUILayout.PropertyField(it, new GUIContent(label, it.tooltip), true);
            else
                EditorGUILayout.PropertyField(it, true);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
#endif