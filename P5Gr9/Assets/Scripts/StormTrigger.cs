using UnityEngine;

// A box zone on the chair's path. When the player enters it, it tells the
// StormManager to do something (start the storm, end it, etc.).
//
// It doesn't need a Rigidbody, tag or collider on the chair: it simply checks
// whether the player's head (the Main Camera) is inside the box.
// The box is drawn in the Scene view so you can place it.
[RequireComponent(typeof(BoxCollider))]
public class StormTrigger : MonoBehaviour
{
    public enum StormAction
    {
        BeginStorm,
        BigLightningStrike,
        CreatureFliesIntoClouds,
        EndStorm
    }

    public StormAction action = StormAction.BeginStorm;

    [Tooltip("Leave empty to find it automatically.")]
    public StormManager stormManager;

    [Tooltip("What has to enter the zone. Leave empty to use the player's head (Main Camera).")]
    public Transform player;

    public bool onlyOnce = true;

    BoxCollider box;
    bool wasInside;
    bool fired;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void Awake()
    {
        box = GetComponent<BoxCollider>();
        box.isTrigger = true; // so it never blocks anything

        if (stormManager == null)
            stormManager = FindFirstObjectByType<StormManager>();

        if (stormManager == null)
            Debug.LogWarning($"{name}: no StormManager found in the scene.");
    }

    void Update()
    {
        if (fired && onlyOnce)
            return;

        if (stormManager == null)
            return;

        if (player == null)
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;
            player = cam.transform;
        }

        bool inside = Contains(player.position);
        if (inside && !wasInside)
            Fire();

        wasInside = inside;
    }

    bool Contains(Vector3 worldPoint)
    {
        Vector3 p = transform.InverseTransformPoint(worldPoint) - box.center;
        Vector3 half = box.size * 0.5f;

        return Mathf.Abs(p.x) <= half.x
            && Mathf.Abs(p.y) <= half.y
            && Mathf.Abs(p.z) <= half.z;
    }

    void Fire()
    {
        fired = true;

        switch (action)
        {
            case StormAction.BeginStorm:
                stormManager.BeginStorm();
                break;
            case StormAction.BigLightningStrike:
                stormManager.BigLightningStrike();
                break;
            case StormAction.CreatureFliesIntoClouds:
                stormManager.CreatureFliesIntoClouds();
                break;
            case StormAction.EndStorm:
                stormManager.EndStorm();
                break;
        }
    }

    void OnDrawGizmos()
    {
        BoxCollider b = GetComponent<BoxCollider>();
        if (b == null)
            return;

        Color color;
        switch (action)
        {
            case StormAction.BeginStorm: color = new Color(0.3f, 0.5f, 1f); break;
            case StormAction.BigLightningStrike: color = Color.yellow; break;
            case StormAction.CreatureFliesIntoClouds: color = Color.cyan; break;
            default: color = Color.green; break;
        }

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(color.r, color.g, color.b, 0.15f);
        Gizmos.DrawCube(b.center, b.size);
        Gizmos.color = color;
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
