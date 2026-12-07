using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;

public class HQ : MonoBehaviour
{
    public TMP_Text texto;
    public Image HQPanel;
    public DialogData dialog;
    public DialogData HQFinal;
    public static bool isFinal = false;
    UIGlitch glitch;

    float tempoPorLetra = 0.03f;

    bool animandoTexto;
    string textoAtualCompleto;
    LTDescr tweenAtual;
    bool dialogoAberto = false;
    void Start()
    {
        if (!isFinal)
        {
            IniciarDialogo(dialog);
        }
        else
        {
            MusicManager.instance.PlayMusic(11);
            IniciarDialogo(HQFinal);
        }
    }

    public void IniciarDialogo(DialogData dialogoInicial)
    {

        glitch = HQPanel.GetComponent<UIGlitch>();
        glitch.PlayGlitch();
        dialog = dialogoInicial;
        if (dialog == null)
        {
            //Debug.LogError("Dialogo inicial é nulo");
            return;
        }
        //Debug.Log("Texto recebido: " + dialog.text);
        dialogoAberto = true;
        MostrarTextoAnimado(dialog.text, dialog.profileImage);
    }
    public void Proximo(InputAction.CallbackContext context)
    {
        if (dialogoAberto == false)
            return;
        if (context.performed)
        {
            if (animandoTexto)
            {
                MostrarTextoInstantaneo();
                return;
            }
            if (dialog.nextDialog[0] == null)
            {
                if (isFinal)
                {
                    LoadingScreen.instance.LoadScene("Menu", 0);
                }
                else
                {
                    LoadingScreen.instance.LoadScene("Lobby", 1);
                }

                    dialogoAberto = false;
            }
            else
            {
                dialog = dialog.nextDialog[0];
                MostrarTextoAnimado(dialog.text, dialog.profileImage);
            }
        }
    }

    public void Voltar(InputAction.CallbackContext context)
    {
        if (dialogoAberto == false)
            return;
        if (context.performed)
        {
            if (animandoTexto)
            {
                MostrarTextoInstantaneo();
                return;
            }
            dialog = dialog.nextDialog[1];
            MostrarTextoAnimado(dialog.text, dialog.profileImage);
        }
    }
    void MostrarTextoAnimado(string novoTexto, Sprite sprite)
    {
        if (tweenAtual != null)
            LeanTween.cancel(gameObject);

        StopAllCoroutines();

        HQPanel.sprite = sprite;

        textoAtualCompleto = novoTexto;
        animandoTexto = true;

        texto.text = novoTexto;
        texto.maxVisibleCharacters = 0;

        int totalCaracteres = novoTexto.Length;
        float duracao = totalCaracteres * tempoPorLetra;

        tweenAtual = LeanTween.value(gameObject, 0, totalCaracteres, duracao)
            .setEase(LeanTweenType.linear)
            .setOnUpdate((float valor) =>
            {
                int letrasVisiveis = Mathf.FloorToInt(valor);

                if (letrasVisiveis != texto.maxVisibleCharacters)
                {
                    texto.maxVisibleCharacters = letrasVisiveis;

                    if (letrasVisiveis > 0)
                    {
                        StartCoroutine(PularLetra(letrasVisiveis - 1));
                    }
                }
            })
            .setOnComplete(() =>
            {
                animandoTexto = false;
                texto.maxVisibleCharacters = totalCaracteres;
                texto.ForceMeshUpdate();
                texto.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            });
    }
    void MostrarTextoInstantaneo()
    {
        if (tweenAtual != null)
            LeanTween.cancel(gameObject);

        StopAllCoroutines();

        animandoTexto = false;
        texto.text = textoAtualCompleto;
        texto.maxVisibleCharacters = textoAtualCompleto.Length;
        texto.ForceMeshUpdate();
        texto.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    public IEnumerator PularLetra(int index)
    {
        texto.ForceMeshUpdate();

        TMP_TextInfo textInfo = texto.textInfo;

        if (index >= textInfo.characterCount) yield break;
        if (!textInfo.characterInfo[index].isVisible) yield break;

        TMP_CharacterInfo charInfo = textInfo.characterInfo[index];
        int materialIndex = charInfo.materialReferenceIndex;
        int vertexIndex = charInfo.vertexIndex;

        Vector3[] vertices = textInfo.meshInfo[materialIndex].vertices;
        Vector3[] originalVertices = new Vector3[4];

        for (int i = 0; i < 4; i++)
            originalVertices[i] = vertices[vertexIndex + i];

        float duracao = tempoPorLetra;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += Time.deltaTime;

            float offsetY = Mathf.Sin((tempo / duracao) * Mathf.PI) * 16.67f;

            for (int i = 0; i < 4; i++)
                vertices[vertexIndex + i] = originalVertices[i] + new Vector3(0, offsetY, 0);

            texto.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            yield return null;
        }

        for (int i = 0; i < 4; i++)
            vertices[vertexIndex + i] = originalVertices[i];

        texto.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }
}
