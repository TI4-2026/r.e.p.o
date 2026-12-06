
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Rendering;

public class PlayerTimeControl : MonoBehaviour
{
    [Header("Time Stop")]
    [SerializeField] private float tempoTimeStop = 5f;
    [SerializeField] private float cooldown = 10f;

    [Header("UI")]
    [SerializeField] private Slider slider;

    [Header("Global Volume")]
    [SerializeField] private Volume globalVolume;
    [SerializeField] private VolumeProfile future, past;
    [SerializeField] private VolumeProfile timeStop;

    private bool tempoParado = false;
    private bool podeUsarTimeStop = true;

    private TimeManager timeManager;
    private Coroutine rotinaAtual;

    void Start()
    {
        timeManager = TimeManager.Instance;

        AtualizarSlider(cooldown, cooldown);
        globalVolume.sharedProfile = future;
    }

    void AtualizarSlider(float valor, float valorMax)
    {
        slider.minValue = 0f;
        slider.maxValue = valorMax;
        slider.value = Mathf.Clamp(valor, 0f, valorMax);
    }

    public void TimeStop(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        // Se o tempo já estiver parado, encerra o efeito.
        if (tempoParado)
        {
            if (rotinaAtual != null)
            {
                StopCoroutine(rotinaAtual);
            }

            rotinaAtual = StartCoroutine(ChangeBack(0f));
        }
        // Se estiver disponível, ativa o Time Stop.
        else if (podeUsarTimeStop)
        {
            podeUsarTimeStop = false;
            tempoParado = true;

            timeManager.SetTimeMultiplier(0f);

            globalVolume.sharedProfile = timeStop;
            GameManager.Instance.Hud.TimeChangeEffect(2f, false);

            AtualizarSlider(tempoTimeStop, tempoTimeStop);

            rotinaAtual = StartCoroutine(ChangeBack(tempoTimeStop));
        }
    }

    IEnumerator ChangeBack(float tempoAtual)
    {
        while (tempoAtual > 0f)
        {
            tempoAtual -= Time.deltaTime;

            AtualizarSlider(tempoAtual, tempoTimeStop);

            yield return null;
        }

        AtualizarSlider(0f, cooldown);

        timeManager.SetTimeMultiplier(1f);
        if (TimeTravel.isFuture)
        {
            globalVolume.sharedProfile = future;
        }
        else
        {
            globalVolume.sharedProfile = past;
        }

        tempoParado = false;

        yield return StartCoroutine(Cooldown());

        podeUsarTimeStop = true;

        rotinaAtual = null;
    }

    IEnumerator Cooldown()
    {
        float tempoAtual = 0f;

        while (tempoAtual < cooldown)
        {
            tempoAtual += Time.deltaTime;

            AtualizarSlider(tempoAtual, cooldown);

            yield return null;
        }

        AtualizarSlider(cooldown, cooldown);
    }
}
