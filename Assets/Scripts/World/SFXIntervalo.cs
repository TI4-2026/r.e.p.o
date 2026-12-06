using UnityEngine;
using UnityEngine.UIElements;

public class SFXIntervalo : MonoBehaviour
{
    public AudioClip audioclip;
    public float intervalo;
    private float tempoatual;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        tempoatual = 0;
    }

    // Update is called once per frame
    void Update()
    {
        tempoatual += Time.deltaTime;
        if (tempoatual >= intervalo)
        {
            MusicManager.PlaySound(audioclip, transform.position);
            tempoatual = 0;
        }
    }
}
