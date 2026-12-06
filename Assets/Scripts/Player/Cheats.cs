using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class Cheats : MonoBehaviour
{
    [SerializeField] private string scene1;
    [SerializeField] private string scene2;
    [SerializeField] private string scene3;
    [SerializeField] private float healAmount = 100f;

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.jKey.wasPressedThisFrame)
            LoadScene1();

        if (Keyboard.current.kKey.wasPressedThisFrame)
            LoadScene2();

        if (Keyboard.current.lKey.wasPressedThisFrame)
            LoadScene3();

        if (Keyboard.current.uKey.wasPressedThisFrame)
            HealPlayer();
    }

    public void LoadScene1()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene1);
    }

    public void LoadScene2()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene2);
    }

    public void LoadScene3()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene3);
    }

    public void HealPlayer()
    {
        GameManager.Instance.player
            .GetComponent<PlayerLife>().Heal(healAmount);
    }
}