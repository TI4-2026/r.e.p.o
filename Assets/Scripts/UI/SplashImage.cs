using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

public class SplashImage : MonoBehaviour
{
    [Header("CanvasGroup")]
    [SerializeField] CanvasGroup canvasGroup;

    [Header("Timing")]
    [SerializeField] float fadeIn;
    [SerializeField] float fadeOut;
    [SerializeField] bool confirmed = false;

    [Header("Scene")]
    [SerializeField] string nextScene;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StartCoroutine(ShowSplash());
    }

    void FixedUpdate()
    {
        if (confirmed)
        {
            StartCoroutine(StartGame());
        }
    }

    IEnumerator ShowSplash()
    {
        yield return StartCoroutine(Fade(0f, 1f, fadeIn));
    }

    IEnumerator StartGame()
    {
        yield return StartCoroutine(Fade(1f, 0f, fadeOut));

        SceneManager.LoadScene(nextScene);
    }

    IEnumerator Fade(float start, float end, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            canvasGroup.alpha = Mathf.Lerp(start, end, elapsed / duration);

            yield return null;
        }

        canvasGroup.alpha = end;
    }

    public void Confirmed()
    {
        confirmed = true;
    }
}
