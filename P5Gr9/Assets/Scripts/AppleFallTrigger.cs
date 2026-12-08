
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class AppleFallTrigger : MonoBehaviour
{
    [Header("Apple")]
    public FallingApple apple;

    [Header("Player")]
    [Tooltip("Leave empty to use the Main Camera.")]
    public Transform player;

    [Header("Settings")]
    public bool onlyOnce = true;

    private BoxCollider triggerBox;
    private Rigidbody appleRb;

    private bool triggered = false;
    private bool wasInside = false;

    private void Awake()
    {
        triggerBox = GetComponent<BoxCollider>();
        triggerBox.isTrigger = true;

        if (apple != null)
        {
            appleRb = apple.GetComponent<Rigidbody>();

            // Keep the apple suspended until triggered.
            apple.enabled = false;

            if (appleRb != null)
            {
                appleRb.useGravity = false;
                appleRb.isKinematic = true;
                appleRb.constraints = RigidbodyConstraints.None;
            }
        }
        else
        {
            Debug.LogError(
                "AppleFallTrigger: Apple reference is missing!"
            );
        }
    }

    private void Update()
    {
        if (triggered && onlyOnce)
            return;

        if (player == null)
        {
            Camera cam = Camera.main;

            if (cam == null)
                return;

            player = cam.transform;
        }

        bool isInside = IsInsideTrigger(player.position);

        if (isInside && !wasInside)
        {
            DropApple();
        }

        wasInside = isInside;
    }

    private bool IsInsideTrigger(Vector3 worldPosition)
    {
        Vector3 localPosition =
            transform.InverseTransformPoint(worldPosition)
            - triggerBox.center;

        Vector3 halfSize = triggerBox.size * 0.5f;

        return Mathf.Abs(localPosition.x) <= halfSize.x
            && Mathf.Abs(localPosition.y) <= halfSize.y
            && Mathf.Abs(localPosition.z) <= halfSize.z;
    }

    public void DropApple()
    {
        if (triggered && onlyOnce)
            return;

        if (apple == null)
        {
            Debug.LogError("Apple reference is missing!");
            return;
        }

        triggered = true;

        // Enabling FallingApple for the first time
        // allows its Start() method to run.
        apple.enabled = true;

        Debug.Log(
            "Apple triggered! Falling after "
            + apple.fallDelay + " seconds."
        );
    }
}
