
using System.Collections;
using UnityEngine;

public abstract class ChasePlayer : MonoBehaviour, ITimeAffectable
{
    [Header("Detectar")]
    [SerializeField] protected Transform player;
    [SerializeField] protected float detectionRange = 2f;

    [Header("Movimento")]
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float rotationSpeed = 10f;
    [SerializeField] protected bool canFly = false;
    public float timeMultiplier { get; set; } = 1f;
    public float multiplicadorAtual;
    [Header("Antiqueda")]
    private float groundCheckDistance = 1f;
    private float groundCheckHeight = 0.5f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Efeitos")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioClip soundEffect;
    private bool soundInCooldown = false;

    protected Rigidbody rb;
    protected bool isSpawning = false;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    protected virtual void FixedUpdate()
    {
        TimeManager.Instance.Register(this);
        multiplicadorAtual = timeMultiplier;
        if (animator != null)
            animator.speed = timeMultiplier;

        if (isSpawning)
            return;

        float distance = Vector3.Distance(transform.position, player.position);

        if (distance <= detectionRange)
        {
            Vector3 direction = GetDirectionToPlayer();

            LookAtPlayer(direction);
            Move(direction);
            if(!soundInCooldown&&timeMultiplier!=0)
                StartCoroutine(PlaySound());
        }
        else
        {
            StopMovement();

            if (animator != null)
                animator.SetFloat("Speed", 0f);
        }
    }

    protected Vector3 GetDirectionToPlayer()
    {
        Vector3 direction = player.position - transform.position;

        if (!canFly)
            direction.y = 0f;

        return direction.normalized;
    }

    protected virtual void LookAtPlayer(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        rb.MoveRotation(Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime * timeMultiplier
        ));
    }

    protected virtual void Move(Vector3 direction)
    {
        Vector3 velocity = direction * moveSpeed * timeMultiplier;

        if (animator != null)
            animator.SetFloat("Speed", velocity.magnitude);

        if (!canFly)
        {
            if (!HasGroundAhead(direction))
            {
                StopMovement();

                if (animator != null)
                    animator.SetFloat("Speed", 0f);

                return;
            }

            direction.y = 0f;
        }

        rb.linearVelocity = new Vector3(
            velocity.x,
            velocity.y,
            velocity.z
        );
    }

    protected virtual void StopMovement()
    {
        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            0f
        );
    }

    private bool HasGroundAhead(Vector3 direction)
    {
        Vector3 origin = transform.position
            + direction * groundCheckDistance
            + Vector3.up * groundCheckHeight;

        float rayLength = groundCheckHeight + 2f;

        return Physics.Raycast(
            origin,
            Vector3.down,
            rayLength,
            groundLayer
        );
    }

    IEnumerator PlaySound()
    {
        soundInCooldown = true;
        MusicManager.PlaySound(soundEffect, transform.position);
        yield return new WaitForSeconds(30f);
        soundInCooldown = false;
    }
}
