
using UnityEngine;
using UnityEngine.VFX;

[RequireComponent(typeof(VisualEffect))]
public class VFXTimeAffected : MonoBehaviour, ITimeAffectable
{
    private VisualEffect visualEffect;

    public float timeMultiplier { get; set; } = 1f;

    void Awake()
    {
        visualEffect = GetComponent<VisualEffect>();
    }

    void FixedUpdate()
    {
        TimeManager.Instance.Register(this);
        visualEffect.playRate = timeMultiplier;
    }
}
