using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class BlockTimeTravelArea : MonoBehaviour
{
    [Tooltip("Dialogo que sera mostrado quando o player tentar mudar de tempo na regiao bloqueada.")]
    [SerializeField] DialogData dialog;
    [SerializeField] DialogData shortDialog;
    private int playerBlocked = 0;

    private void Start()
    {
        PlayerPrefs.GetInt("playerBlocked", 0);
    }

    //remover na versão final, isso é só para debug
    private void Update()
    {
        if (Keyboard.current[Key.Semicolon].wasPressedThisFrame)
        {
            playerBlocked = 0;
            PlayerPrefs.SetInt("playerBlocked", playerBlocked);
            Debug.Log("A variável playerBlocked foi resetada, tirem o script depois em BlockTimeTravelArea.cs");
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (playerBlocked == 0)
            {
                playerBlocked = 1;
                TimeTravel.Instance.BlockTimeTravel(gameObject, dialog);
                PlayerPrefs.SetInt("playerBlocked", playerBlocked);
            }
            else
            {
                TimeTravel.Instance.BlockTimeTravel(gameObject, shortDialog);
                PlayerPrefs.SetInt("playerBlocked", playerBlocked);
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            TimeTravel.Instance.UnblockTimeTravel(gameObject);
        }
    }
}
