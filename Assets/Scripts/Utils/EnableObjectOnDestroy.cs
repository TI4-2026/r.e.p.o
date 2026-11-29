using System;
using UnityEngine;

public class EnableObjectOnDestroy : MonoBehaviour
{
    [SerializeField] private GameObject[] objectsToEnable;

    private void Start()
    {
        foreach (var obj in objectsToEnable)
        {
            if (obj != null) obj.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        foreach (var obj in objectsToEnable)
        {
            if (obj != null) obj.SetActive(true);
        }
    }
}
