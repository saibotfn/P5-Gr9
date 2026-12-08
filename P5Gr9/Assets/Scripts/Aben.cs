using UnityEngine;

// Put this on the glowing creature (Aben).
//
// When the storm starts, this takes over the creature's movement: it races ahead
// of the chair and darts around faster and faster, like it's trying to reach safety.
// FlyIntoClouds() sends it up into the clouds, where it shrinks, fades and disappears.
//
// It runs after other scripts and Animators, so it wins even if something else
// still tries to move the creature.
[DefaultExecutionOrder(1000)]
public class Aben : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The chair the player sits in. Leave empty to use the player's head (Main Camera), but the chair works better.")]
    public Transform chair;

    [Tooltip("An empty GameObject placed inside the clouds. The creature flies into it at the end.")]
    public Transform cloudTarget;

    [Tooltip("Whatever moved the creature before the storm (its follow script, Spline Animate, ...). Switched off when the storm takes over. Drag in the component, not the GameObject.")]
    public Behaviour[] disableWhenStormStarts;

    [Header("Fleeing from the storm")]
    [Tooltip("How far ahead of the chair it flies.")]
    public float leadDistance = 12f;

    [Tooltip("How high above the chair it flies.")]
    public float height = 2f;

    [Tooltip("Seconds it takes to go from calm to panicked.")]
    public float speedUpTime = 4f;

    public float dartWidth = 3f;
    public float dartHeight = 1.5f;

    [Tooltip("How quickly it darts around when calm and when panicked.")]
    public float calmDartSpeed = 0.25f;
    public float panicDartSpeed = 1.2f;

    [Tooltip("Animation speed multiplier while fleeing (only if it has an Animator).")]
    public float panicAnimationSpeed = 2f;

    [Header("Flying into the clouds")]
    public float escapeDuration = 4f;

    [Tooltip("Turn to face the way it's flying. Turn off if the model faces the wrong way.")]
    public bool faceMovementDirection = true;

    [Tooltip("Shrink, fade its lights and switch it off when it reaches the clouds.")]
    public bool disappearInClouds = true;

    enum State { Normal, Fleeing, Escaping, Gone }
    State state = State.Normal;

    Vector3 position;
    Vector3 velocity;
    Quaternion rotation;

    Vector3 travelDirection = Vector3.forward;
    Vector3 lastChairPosition;
    bool hasLastChairPosition;

    float fleeTimer;
    float dartPhase;
    float startLead;
    float startHeight;

    float escapeTimer;
    Vector3 escapeStart;
    Vector3 escapeBend;
    Vector3 escapeEnd;

    Animator animator;
    float originalAnimatorSpeed = 1f;
    Light[] lights;
    float[] lightIntensities;
    Vector3 originalScale;

    void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
            originalAnimatorSpeed = animator.speed;

        lights = GetComponentsInChildren<Light>();
        lightIntensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            lightIntensities[i] = lights[i].intensity;

        originalScale = transform.localScale;
    }

    // Called by the StormManager when the storm begins.
    public void StartFleeing()
    {
        if (state != State.Normal)
            return;

        Transform c = GetChair();
        if (c == null)
        {
            Debug.LogWarning($"{name}: no chair or Main Camera found, so the creature can't flee.");
            return;
        }

        if (disableWhenStormStarts != null)
        {
            foreach (Behaviour b in disableWhenStormStarts)
                if (b != null)
                    b.enabled = false;
        }

        position = transform.position;
        rotation = transform.rotation;
        velocity = Vector3.zero;

        if (!hasLastChairPosition)
            travelDirection = c.forward;

        Vector3 offset = position - c.position;
        startLead = Mathf.Max(2f, Vector3.Dot(offset, travelDirection));
        startHeight = offset.y;
        fleeTimer = 0f;

        state = State.Fleeing;
    }

    // Called by the StormManager (or a trigger zone) at the end.
    public void FlyIntoClouds()
    {
        if (state == State.Escaping || state == State.Gone)
            return;

        if (state == State.Normal)
            StartFleeing();

        if (state != State.Fleeing)
            return;

        Transform c = GetChair();

        escapeStart = position;
        escapeEnd = cloudTarget != null
            ? cloudTarget.position
            : c.position + travelDirection * 60f + Vector3.up * 40f;

        // Bend the path so it keeps going forward a bit before swooping up into the clouds.
        float distance = Vector3.Distance(escapeStart, escapeEnd);
        escapeBend = escapeStart + travelDirection * distance * 0.4f;

        escapeTimer = 0f;
        state = State.Escaping;
    }

    void LateUpdate()
    {
        Transform c = GetChair();
        if (c == null)
            return;

        TrackChair(c);

        if (state == State.Fleeing)
            Flee(c);
        else if (state == State.Escaping)
            Escape();
    }

    // Works out which way the chair is travelling, so "ahead" is always the right way.
    void TrackChair(Transform c)
    {
        Vector3 p = c.position;

        if (!hasLastChairPosition)
        {
            travelDirection = c.forward;
            hasLastChairPosition = true;
        }
        else if (Time.deltaTime > 0f)
        {
            Vector3 chairVelocity = (p - lastChairPosition) / Time.deltaTime;
            if (chairVelocity.sqrMagnitude > 0.04f) // moving faster than 0.2 m/s
            {
                float follow = 1f - Mathf.Exp(-2f * Time.deltaTime);
                travelDirection = Vector3.Slerp(travelDirection, chairVelocity.normalized, follow).normalized;
            }
        }

        lastChairPosition = p;
    }

    void Flee(Transform c)
    {
        fleeTimer += Time.deltaTime;
        float panic = Mathf.SmoothStep(0f, 1f, fleeTimer / Mathf.Max(0.01f, speedUpTime));

        Vector3 forward = travelDirection;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        if (right.sqrMagnitude < 0.001f)
            right = c.right;
        right.Normalize();

        // Darting gets quicker and wider as it panics.
        dartPhase += Time.deltaTime * Mathf.Lerp(calmDartSpeed, panicDartSpeed, panic);
        float side = (Mathf.PerlinNoise(dartPhase, 0.37f) - 0.5f) * 2f;
        float upDown = (Mathf.PerlinNoise(0.71f, dartPhase) - 0.5f) * 2f;
        float dartAmount = Mathf.Lerp(0.3f, 1f, panic);

        Vector3 target = c.position
            + forward * Mathf.Lerp(startLead, leadDistance, panic)
            + Vector3.up * Mathf.Lerp(startHeight, height, panic)
            + right * side * dartWidth * dartAmount
            + Vector3.up * upDown * dartHeight * dartAmount;

        // Follows more tightly (moves quicker) the more it panics.
        float smoothTime = Mathf.Lerp(0.8f, 0.3f, panic);
        MoveTo(Vector3.SmoothDamp(position, target, ref velocity, smoothTime));

        if (animator != null)
            animator.speed = originalAnimatorSpeed * Mathf.Lerp(1f, panicAnimationSpeed, panic);
    }

    void Escape()
    {
        escapeTimer += Time.deltaTime;
        float t = Mathf.Clamp01(escapeTimer / Mathf.Max(0.01f, escapeDuration));

        if (cloudTarget != null)
            escapeEnd = cloudTarget.position;

        // Starts moving right away and keeps speeding up.
        float e = Mathf.Lerp(t, t * t, 0.6f);
        Vector3 a = Vector3.Lerp(escapeStart, escapeBend, e);
        Vector3 b = Vector3.Lerp(escapeBend, escapeEnd, e);
        MoveTo(Vector3.Lerp(a, b, e));

        if (disappearInClouds)
            SetVisible(1f - Mathf.InverseLerp(0.6f, 1f, t));

        if (t >= 1f)
        {
            state = State.Gone;

            if (animator != null)
                animator.speed = originalAnimatorSpeed;

            if (disappearInClouds)
            {
                SetVisible(1f); // back to normal, in case you switch it on again later
                gameObject.SetActive(false);
            }
        }
    }

    void MoveTo(Vector3 newPosition)
    {
        Vector3 moved = newPosition - position;
        position = newPosition;
        transform.position = position;

        if (!faceMovementDirection)
            return;

        if (moved.sqrMagnitude > 0.000001f)
        {
            Quaternion look = Quaternion.LookRotation(moved.normalized, Vector3.up);
            rotation = Quaternion.Slerp(rotation, look, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        transform.rotation = rotation;
    }

    // 1 = fully visible, 0 = shrunk with its lights off.
    void SetVisible(float amount)
    {
        transform.localScale = originalScale * Mathf.Lerp(0.15f, 1f, amount);

        for (int i = 0; i < lights.Length; i++)
            if (lights[i] != null)
                lights[i].intensity = lightIntensities[i] * amount;
    }

    Transform GetChair()
    {
        if (chair != null)
            return chair;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }
}
