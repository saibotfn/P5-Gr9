



using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class FallingApple : MonoBehaviour
{
    [Header("Apple Settings")]
    public float fallDelay = 3f;
    public string groundTag = "Ground";

    [Header("Keyboard Testing")]
    public float throwForce = 7f;
    public float upwardForce = 2f;

    private Rigidbody rb;
    private XRGrabInteractable grabInteractable;
    private bool landed;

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

    private void Update()
    {
        // Press K to throw the apple for testing.
        if (Keyboard.current != null &&
            Keyboard.current.kKey.wasPressedThisFrame)
        {
            ThrowApple();
        }
    }

    private IEnumerator DropApple()
    {
        yield return new WaitForSeconds(fallDelay);

        rb.isKinematic = false;
        rb.useGravity = true;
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

            rb.isKinematic = true;
            rb.useGravity = false;

            Debug.Log("Apple landed and is waiting to be picked up!");
        }
    }

    private void OnGrabbed(SelectEnterEventArgs args)
    {
        landed = false;

        rb.isKinematic = false;
        rb.useGravity = true;

        Debug.Log("Apple picked up!");
    }

    private void ThrowApple()
    {
        if (rb == null)
            return;

        Transform cameraTransform = Camera.main != null
            ? Camera.main.transform
            : transform;

        Vector3 direction = cameraTransform.forward;

        landed = false;

        rb.isKinematic = false;
        rb.useGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 force =
            direction * throwForce +
            Vector3.up * upwardForce;

        rb.AddForce(force, ForceMode.Impulse);

        Debug.Log("Apple thrown using keyboard!");
    }
}


