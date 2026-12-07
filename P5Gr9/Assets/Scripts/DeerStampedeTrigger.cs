
using UnityEngine;

public class DeerStampedeTrigger : MonoBehaviour
{
    [Header("Stampede Settings")]
    public Transform runDirection;
    public float runSpeed = 5f;

    private bool triggered = false;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered)
            return;

        if (!other.CompareTag("Player") &&
            !other.transform.root.CompareTag("Player"))
            return;

        triggered = true;

        Vector3 direction = runDirection != null
            ? runDirection.forward
            : transform.forward;

        direction.y = 0f;
        direction.Normalize();

        DeerPatrol[] allDeer =
            FindObjectsOfType<DeerPatrol>();

        foreach (DeerPatrol deer in allDeer)
        {
            deer.StartStampede(direction, runSpeed);
        }

        Debug.Log("All deer started the stampede!");
    }
}

