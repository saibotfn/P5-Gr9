
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class DeerStampedeTrigger : MonoBehaviour
{
    [Header("Stampede Settings")]
    public float runSpeed = 5f;

    [Header("Player")]
    [Tooltip("Leave empty to use the Main Camera.")]
    public Transform player;

    [Header("Settings")]
    public bool onlyOnce = true;

    private BoxCollider triggerBox;
    private bool triggered = false;
    private bool wasInside = false;

    private void Awake()
    {
        triggerBox = GetComponent<BoxCollider>();
        triggerBox.isTrigger = true;
    }

    private void Update()
    {
        if (triggered && onlyOnce)
            return;

        // Find the player's VR camera automatically.
        if (player == null)
        {
            Camera cam = Camera.main;

            if (cam == null)
                return;

            player = cam.transform;
        }

        // Check whether the player is inside the zone.
        bool isInside = IsInsideTrigger(player.position);

        if (isInside && !wasInside)
        {
            StartDeerStampede();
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

    public void StartDeerStampede()
    {
        if (triggered && onlyOnce)
            return;

        triggered = true;

        DeerPatrol[] allDeer =
            FindObjectsByType<DeerPatrol>(
                FindObjectsSortMode.None
            );

        foreach (DeerPatrol deer in allDeer)
        {
            deer.StartStampede(
                deer.transform.forward,
                runSpeed
            );
        }

        Debug.Log(
            "Deer stampede started! Deer count: "
            + allDeer.Length
        );
    }
}
