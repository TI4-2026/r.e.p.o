using UnityEngine;

public class ForcedTimeTravel : MonoBehaviour
{
    public bool changetoFuture;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (changetoFuture && !TimeTravel.isFuture)
            {
                TimeTravel.Instance.OnChangeTime();
            }else if (!changetoFuture && TimeTravel.isFuture)
            {
                TimeTravel.Instance.OnChangeTime();
            }
            Destroy(gameObject);
        }
    }
}
