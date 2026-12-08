
using UnityEngine;

public class AppleFallTrigger : MonoBehaviour
{
    [Header("Apple")]
    public FallingApple apple;

    private Rigidbody appleRb;
    private bool triggered = false;

    private void Awake()
    {
        if (apple != null)
        {
            appleRb = apple.GetComponent<Rigidbody>();

            // Suspend the apple immediately.
            apple.enabled = false;

            if (appleRb != null)
            {
                appleRb.useGravity = false;
                appleRb.isKinematic = true;
                appleRb.constraints = RigidbodyConstraints.None;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered)
            return;

        Transform current = other.transform;
        bool isPlayer = false;

        while (current != null)
        {
            if (current.CompareTag("Player"))
            {
                isPlayer = true;
                break;
            }

            current = current.parent;
        }

        if (!isPlayer)
            return;

        triggered = true;

        Debug.Log("Player entered apple trigger!");

        if (apple != null)
        {
            // Activate the existing FallingApple script.
            // Its Start() method begins the 3-second countdown.
            apple.enabled = true;

            Debug.Log("Apple activated. Falling in 3 seconds!");
        }
        else
        {
            Debug.LogError("Apple reference is missing!");
        }
    }
}
