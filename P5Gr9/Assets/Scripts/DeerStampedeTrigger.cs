

using UnityEngine;

public class DeerStampedeTrigger : MonoBehaviour
{
    [Header("Stampede Settings")]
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

        DeerPatrol[] allDeer =
            FindObjectsByType<DeerPatrol>(
                FindObjectsSortMode.None
            );

        foreach (DeerPatrol deer in allDeer)
        {
            // Every deer uses its own forward direction.
            deer.StartStampede(
                deer.transform.forward,
                runSpeed
            );
        }

        Debug.Log("All deer started running!");
    }
}


