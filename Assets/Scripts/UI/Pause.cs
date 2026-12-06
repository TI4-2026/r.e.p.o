using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Pause : MonoBehaviour
{
    public GameObject pauseMenu;
    public GameObject optionsMenu;
    public GameObject helpMenu;
    public GameObject featureMenu;
    public GameObject[] PauseComponents;
    [SerializeField] private AudioClip glitchSoundSfx;

    bool optionsMenuOpen = false;
    bool helpMenuOpen = false;

    public void PauseGame(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (pauseMenu.activeSelf == false)
            {
                pauseMenu.SetActive(true);
                AnimarComponentes();

                Time.timeScale = 0f;
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;

            }
            else if (pauseMenu.activeSelf == true && optionsMenuOpen == false&&!helpMenuOpen)
            {
                pauseMenu.SetActive(false);

                Time.timeScale = 1f;
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
        }
    }

    void AnimarComponentes()
{
    for (int i = 0; i < PauseComponents.Length; i++)
    {
        GameObject componente = PauseComponents[i];

        componente.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);

        LeanTween.scale(componente, Vector3.one, 0.5f)
            .setEase(LeanTweenType.easeOutBack)
            .setIgnoreTimeScale(true)
            .setDelay(i * 0.3f).setOnComplete(() =>
            {
                UIGlitch glitch = pauseMenu.GetComponent<UIGlitch>();
                glitch.PlayGlitch();
                MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
            });
    }
}

    public void ResumeGame()
    {
        UIGlitch glitch = pauseMenu.GetComponent<UIGlitch>();
        glitch.ChangeGlitch();
        MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenOptionsMenu()
    {
        UIGlitch glitch = optionsMenu.GetComponent<UIGlitch>();
        glitch.PlayGlitch();
        MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
        optionsMenuOpen = true;
    }

    public void CloseOptionsMenu()
    {
        UIGlitch glitch = optionsMenu.GetComponent<UIGlitch>();
        glitch.ChangeGlitch();
        MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
        optionsMenuOpen = false;
    }

    public void OpenHelpMenu()
    {
        helpMenu.SetActive(true);
        UIGlitch glitch = helpMenu.GetComponent<UIGlitch>();
        glitch.PlayGlitch();
        MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
        helpMenuOpen = true;
    }

    public void CloseHelpMenu()
    {
        if (helpMenu.activeInHierarchy)
        {
            UIGlitch glitch = helpMenu.GetComponent<UIGlitch>();
            glitch.ChangeGlitch();
            MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
        }
        if (featureMenu.activeInHierarchy)
        {
            UIGlitch glitch = featureMenu.GetComponent<UIGlitch>();
            glitch.ChangeGlitch();
            MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
        }
        helpMenuOpen = false;
    }
    public void OpenFeatureMenu()
    {
        featureMenu.SetActive(true);
        UIGlitch glitch = helpMenu.GetComponent<UIGlitch>();
        glitch.ChangeGlitch();
        glitch = featureMenu.GetComponent<UIGlitch>();
        glitch.PlayGlitch();
        MusicManager.PlayFixedSound(glitchSoundSfx, transform.position);
    }

    public void GoToMainMenu()
    {
        UIGlitch glitch = pauseMenu.GetComponent<UIGlitch>();
        glitch.ChangeGlitch();
        Time.timeScale = 1f;
        SceneManager.LoadScene("menu");
    }
}