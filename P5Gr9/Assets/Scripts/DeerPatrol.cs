
using System.Collections;
using UnityEngine;

public class DeerPatrol : MonoBehaviour
{
    [Header("Patrol")]
    public Transform pointA;
    public Transform pointB;
    public float speed = 1.2f;
    public float turnSpeed = 4f;

    [Header("Apple")]
    public float appleApproachSpeed = 1.5f;
    public float eatingDistance = 1.3f;
    public float eatingDuration = 2f;

    [Header("Head Eating Movement")]
    public Transform headBone;
    public Vector3 headDownEuler = new Vector3(35f, 0f, 0f);
    public float headMovementSpeed = 3f;

    [Header("Stampede")]
    public float stampedeSpeed = 5f;
    public bool startStampedeOnStart = false;
    public Vector3 testRunDirection = new Vector3(0f, 0f, 1f);

    [Header("Ground")]
    public LayerMask groundLayers;
    public float groundOffset = 0f;
    public float raycastHeight = 5f;

    [Header("Animation")]
    public Animator animator;

    [Header("Journey")]
    public DeerJourneyPause journeyController;

    private Transform patrolTarget;
    private Transform appleTarget;

    private bool goingToApple;
    private bool eating;
    private bool stampeding;

    private Vector3 stampedeDirection;

    private Quaternion headRestRotation;
    private float headBlend;

    private void Start()
    {
        patrolTarget = pointA;

        if (headBone != null)
            headRestRotation = headBone.localRotation;

        UpdateAnimation(false);
        SnapToGround();

        if (startStampedeOnStart)
        {
            StartStampede(testRunDirection, stampedeSpeed);
        }
    }

    private void Update()
    {
        // Stampede mode
        if (stampeding)
        {
            transform.position +=
                stampedeDirection * stampedeSpeed * Time.deltaTime;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(stampedeDirection),
                turnSpeed * Time.deltaTime
            );

            SnapToGround();
            UpdateRunningAnimation();
            return;
        }

        // Eating mode
        if (eating)
        {
            UpdateAnimation(false);
            return;
        }

        // Walk toward apple
        if (goingToApple && appleTarget != null)
        {
            MoveTowardsApple();
            return;
        }

        // Normal patrol
        if (pointA == null || pointB == null)
            return;

        Vector3 direction = patrolTarget.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude < 0.3f)
        {
            patrolTarget = patrolTarget == pointA ? pointB : pointA;
            return;
        }

        MoveDeer(direction.normalized, speed);
    }

    private void LateUpdate()
    {
        if (headBone == null)
            return;

        float targetBlend = eating ? 1f : 0f;

        headBlend = Mathf.MoveTowards(
            headBlend,
            targetBlend,
            headMovementSpeed * Time.deltaTime
        );

        Quaternion loweredRotation =
            headRestRotation * Quaternion.Euler(headDownEuler);

        headBone.localRotation = Quaternion.Slerp(
            headRestRotation,
            loweredRotation,
            headBlend
        );
    }

    // Called by AppleLanding
    public void GoToApple(Transform apple)
    {
        if (apple == null || eating || stampeding)
            return;

        appleTarget = apple;
        goingToApple = true;

        Debug.Log(name + " is walking toward the apple!");
    }

    private void MoveTowardsApple()
    {
        if (appleTarget == null)
            return;

        Vector3 direction = appleTarget.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= eatingDistance)
        {
            goingToApple = false;
            StartCoroutine(EatApple());
            return;
        }

        MoveDeer(direction.normalized, appleApproachSpeed);
    }

    private void MoveDeer(Vector3 direction, float movementSpeed)
    {
        transform.position +=
            direction.normalized * movementSpeed * Time.deltaTime;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                turnSpeed * Time.deltaTime
            );
        }

        SnapToGround();
        UpdateAnimation(true);
    }

    private IEnumerator EatApple()
    {
        eating = true;
        UpdateAnimation(false);

        Debug.Log(name + " is eating the apple!");

        yield return new WaitForSeconds(eatingDuration);

        if (appleTarget != null)
            Destroy(appleTarget.gameObject);

        appleTarget = null;
        eating = false;
        patrolTarget = pointA;

        // NEW: Continue the Timeline after eating.
        if (journeyController != null)
        {
            journeyController.ResumeJourney();

            Debug.Log(
                "Deer finished eating - journey resumed!"
            );
        }
        else
        {
            Debug.LogWarning(
                "DeerPatrol: Journey Controller is not assigned!"
            );
        }
    }

    // Called by DeerStampedeTrigger
    public void StartStampede(Vector3 direction, float runSpeed)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        StopAllCoroutines();

        stampeding = true;
        eating = false;
        goingToApple = false;

        stampedeDirection = direction.normalized;
        stampedeSpeed = runSpeed;

        Debug.Log(name + " started running!");
    }

    private void UpdateRunningAnimation()
    {
        if (animator == null)
            return;

        animator.SetFloat("Vert", 1f);
        animator.SetFloat("State", 1f);
    }

    private void SnapToGround()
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

    private void UpdateAnimation(bool walking)
    {
        if (animator == null)
            return;

        animator.SetFloat("Vert", walking ? 1f : 0f);
        animator.SetFloat("State", 0f);
    }
}
