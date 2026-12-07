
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

    [Header("Eating Movement")]
    public Transform headBone;
    public Vector3 headDownEuler = new Vector3(35f, 0f, 0f);
    public float headMovementSpeed = 3f;

    [Header("Ground")]
    public LayerMask groundLayers;
    public float groundOffset = 0f;
    public float raycastHeight = 5f;

    [Header("Animation")]
    public Animator animator;

    private Transform patrolTarget;
    private Transform appleTarget;
    private bool goingToApple;
    private bool eating;

    private void Start()
    {
        patrolTarget = pointA;
        UpdateAnimation(false);
        SnapToGround();
    }

    private void Update()
    {
        if (eating)
            return;

        if (goingToApple && appleTarget != null)
        {
            MoveTowardsApple();
            return;
        }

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

    public void GoToApple(Transform apple)
    {
        if (apple == null || eating)
            return;

        appleTarget = apple;
        goingToApple = true;
    }

    private void MoveTowardsApple()
    {
        Vector3 direction = appleTarget.position - transform.position;
        direction.y = 0f;

        if (direction.magnitude <= eatingDistance)
        {
            StartCoroutine(EatApple());
            return;
        }

        MoveDeer(direction.normalized, appleApproachSpeed);
    }

    private void MoveDeer(Vector3 direction, float movementSpeed)
    {
        transform.position += direction * movementSpeed * Time.deltaTime;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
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
        goingToApple = false;
        UpdateAnimation(false);

        if (headBone != null)
        {
            Quaternion originalRotation = headBone.localRotation;
            Quaternion loweredRotation =
                originalRotation * Quaternion.Euler(headDownEuler);

            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime * headMovementSpeed;
                headBone.localRotation = Quaternion.Slerp(
                    originalRotation,
                    loweredRotation,
                    Mathf.Clamp01(t)
                );
                yield return null;
            }

            yield return new WaitForSeconds(eatingDuration);

            t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime * headMovementSpeed;
                headBone.localRotation = Quaternion.Slerp(
                    loweredRotation,
                    originalRotation,
                    Mathf.Clamp01(t)
                );
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(eatingDuration);
        }

        if (appleTarget != null)
            Destroy(appleTarget.gameObject);

        appleTarget = null;
        eating = false;
        patrolTarget = pointA;
    }

    private void SnapToGround()
    {
        Vector3 rayOrigin = transform.position + Vector3.up * raycastHeight;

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


