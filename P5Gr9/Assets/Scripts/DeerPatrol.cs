

using UnityEngine;

public class DeerPatrol : MonoBehaviour
{
    [Header("Walking")]
    public Transform pointA;
    public Transform pointB;
    public float speed = 1.2f;
    public float turnSpeed = 4f;

    [Header("Ground")]
    public LayerMask groundLayers;
    public float groundOffset = 0f;
    public float raycastHeight = 5f;

    [Header("Animation")]
    public Animator animator;

    private Transform target;
    private bool isEating = false;

    void Start()
    {
        target = pointA;

        UpdateAnimation(false);
        SnapToGround();
    }

    void Update()
    {
        if (isEating || pointA == null || pointB == null)
        {
            UpdateAnimation(false);
            return;
        }

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude < 0.3f)
        {
            target = target == pointA ? pointB : pointA;
            return;
        }

        direction.Normalize();

        transform.position +=
            direction * speed * Time.deltaTime;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(direction),
            turnSpeed * Time.deltaTime
        );

        SnapToGround();
        UpdateAnimation(true);
    }

    void SnapToGround()
    {
        Vector3 rayOrigin =
            transform.position + Vector3.up * raycastHeight;

        if (Physics.Raycast(
            rayOrigin,
            Vector3.down,
            out RaycastHit hit,
            raycastHeight + 20f,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            Vector3 position = transform.position;
            position.y = hit.point.y + groundOffset;
            transform.position = position;
        }
    }

    void UpdateAnimation(bool walking)
    {
        if (animator == null)
            return;

        animator.SetFloat("Vert", walking ? 1f : 0f);
        animator.SetFloat("State", 0f);
    }

    public void SetEating(bool value)
    {
        isEating = value;

        UpdateAnimation(false);
    }
}


