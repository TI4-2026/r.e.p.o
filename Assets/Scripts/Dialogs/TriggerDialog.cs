using System.Collections;
using UnityEngine;

public class TriggerDialog : PlayerCollisionObject
{
    public DialogData dialogo;
    private bool dialogLido = false;
    [Header("Configurações")]
    [SerializeField] private bool isDelayed = false;
    [SerializeField] private float delay;
    
    // -------------- Default Methods --------------
    protected override void OnPlayerTriggerEnter(GameObject player)
    {
        if (dialogLido)
            return;

        if (isDelayed)
        {
            StartCoroutine(DelayedDialog());
            return;
        }
        dialogLido = true;
        DialogManager.Instance.IniciarDialogo(dialogo);
    }

    IEnumerator DelayedDialog()
    {
        yield return new WaitForSeconds(delay);
        dialogLido = true;
        DialogManager.Instance.IniciarDialogo(dialogo);
    }
}
