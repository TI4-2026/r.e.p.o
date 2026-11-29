using UnityEngine;
using UnityEngine.UI;

//[CreateAssetMenu(fileName = "DialogData", menuName = "Scriptable Objects/DialogData")]
public class DialogData : ScriptableObject
{
    public Sprite profileImage;
    [TextArea(2, 10)] public string text;
    public DialogData[] nextDialog;
}
