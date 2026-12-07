
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class AppleLanding : MonoBehaviour
{
    [Header("Deer")]
    public DeerPatrol deer;

    [Header("Ground")]
    public string groundTag = "Ground";

    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;

    private bool released;
    private bool hasLanded;

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
            grabInteractable.selectExited.AddListener(OnReleased);
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
            grabInteractable.selectExited.RemoveListener(OnReleased);
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        released = true;
        hasLanded = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!released || hasLanded)
            return;

        if (collision.gameObject.CompareTag(groundTag))
        {
            hasLanded = true;
            StartCoroutine(WaitUntilSettled());
        }
    }

    private IEnumerator WaitUntilSettled()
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
        {
            deer.GoToApple(transform);
            Debug.Log("Deer is going to the apple!");
        }
    }
}
