using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class FallingApple : MonoBehaviour
{
    [Header("Apple Settings")]
    public float fallDelay = 3f;
    public string groundTag = "Ground";

    [SerializeField] private Rigidbody rb;
    private XRGrabInteractable grabInteractable;
    [SerializeField] private bool landed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        grabInteractable = GetComponent<XRGrabInteractable>();
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnGrabbed);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnGrabbed);
        }
    }

    private void Start()
    {
        rb.useGravity = false;
        rb.isKinematic = true;

        StartCoroutine(DropApple());
    }

    private IEnumerator DropApple()
    {
        yield return new WaitForSeconds(fallDelay);

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.None;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (landed)
            return;

        if (collision.gameObject.CompareTag(groundTag))
        {
            landed = true;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            // Keep physics active, but stop the apple moving.
            rb.constraints = RigidbodyConstraints.FreezeAll;

            Debug.Log("Apple landed and is waiting to be picked up!");
        }
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        StartCoroutine(EnableApplePhysics());
    }

    private IEnumerator EnableApplePhysics()
    {
        // Wait until XR Interaction Toolkit has processed the grab.
        yield return null;

        landed = false;
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.None;

        Debug.Log("Apple picked up - physics enabled!");
    }
}


