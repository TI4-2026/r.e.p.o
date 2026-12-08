using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class TransitionSceneTrigger : MonoBehaviour
{
    [SerializeField] private string nextSceneName;
    [SerializeField] private bool isExit;
    [SerializeField] private bool isVictory=false;
    
    private bool isEnabled;
    
    // ----------------- Default Methods -----------------

    private void Start()
    {
        isEnabled = true;
        if (isExit)
        {
            GameManager.Instance.SetExit(this);
            isEnabled = false;
        }
    }

    // ----------------- Public Methods -----------------
    
    public void SetEnabled(bool value)
    {
        isEnabled = value;
    }
    
    // ----------------- Private Methods -----------------
    
    private void OnTriggerEnter(Collider other)
    {
        if (!isEnabled) return;
        
        if (other.CompareTag("Player"))
        {
            StartCoroutine(I_SceneTransition(other.gameObject));
        }
    }
    
    private IEnumerator I_SceneTransition(GameObject player)
    {
        player.GetComponent<PlayerMovement>().SetMovementEnabled(false);
        player.GetComponent<PlayerInteraction>().UnlockCursor();
        GameManager.Instance.Hud.BlackFadeFinishOnMiddle(duration: 0.5f);
        
        yield return new WaitForSeconds(0.5f);

        if (isVictory)
        {
            HQ.isFinal = true;
            InfoManager.Instance.SetVictory(true);
            yield return new WaitForSeconds(3f);
        }

        LoadingScreen.instance.LoadScene(nextSceneName, 11);
    }
}
