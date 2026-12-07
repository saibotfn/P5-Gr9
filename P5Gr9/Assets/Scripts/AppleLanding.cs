
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class AppleLanding : MonoBehaviour
{
    public DeerPatrol deer;
    public string groundTag = "Ground";

    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private bool released;
    private bool hasLanded;

    void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
    }

    void OnEnable()
    {
        if (grabInteractable != null)
            grabInteractable.selectExited.AddListener(OnReleased);
    }

    void OnDisable()
    {
        if (grabInteractable != null)
            grabInteractable.selectExited.RemoveListener(OnReleased);
    }

    void OnReleased(SelectExitEventArgs args)
    {
        released = true;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!released || hasLanded)
            return;

        if (collision.gameObject.CompareTag(groundTag))
        {
            hasLanded = true;
            StartCoroutine(WaitUntilSettled());
        }
    }

    IEnumerator WaitUntilSettled()
    {
        float stillTime = 0f;
        float maxWait = 4f;

        while (stillTime < 0.4f && maxWait > 0f)
        {
            if (rb.linearVelocity.magnitude < 0.15f)
                stillTime += Time.deltaTime;
            else
                stillTime = 0f;

            maxWait -= Time.deltaTime;
            yield return null;
        }

        if (deer != null)
            deer.GoToApple(transform);
    }
}

