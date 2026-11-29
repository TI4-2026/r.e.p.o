
using UnityEngine;

public class DisableOnTargetDestroy : MonoBehaviour
{
    public GameObject target;

    void OnEnable()
    {
        if (target == null)
        {
            gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (target == null)
        {
            gameObject.SetActive(false);
        }
    }
}
