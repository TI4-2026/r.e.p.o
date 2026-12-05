using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    public GameObject loadingScreen;
    public static LoadingScreen instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        DontDestroyOnLoad(gameObject);
    }
    public void LoadScene(string sceneName, int music)
    {
        StartCoroutine(LoadSceneAsync(sceneName, music));
    }

    private IEnumerator LoadSceneAsync(string sceneName, int music)
    {

        ShowLoadingScreen();
        yield return new WaitForSeconds(0.5f);

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        operation.allowSceneActivation = true;

        while (!operation.isDone)
        {
            yield return null;
        }
        MusicManager.instance.PlayMusic(music);
        HideLoadingScreen();
    }

    public void ShowLoadingScreen()
    {
        loadingScreen.SetActive(true);
        UIGlitch glitch = loadingScreen.GetComponent<UIGlitch>();
        glitch.PlayGlitch();
    }

    public void HideLoadingScreen()
    {
        loadingScreen.SetActive(true);
        UIGlitch glitch = loadingScreen.GetComponent<UIGlitch>();
        glitch.ChangeGlitch();
    }
}
