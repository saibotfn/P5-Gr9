
using UnityEngine;
using System.Collections;

public class FallingApple : MonoBehaviour
{
    public float fallDelay = 3f;

    private Rigidbody rb;
    private bool hasLanded = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.useGravity = false;
        rb.isKinematic = true;

        StartCoroutine(DropApple());
    }

    IEnumerator DropApple()
    {
        yield return new WaitForSeconds(fallDelay);

        rb.isKinematic = false;
        rb.useGravity = true;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasLanded)
            return;

        // Only stop when touching the ground
        if (collision.gameObject.CompareTag("Ground"))
        {
            hasLanded = true;

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            rb.isKinematic = true;

            Debug.Log("Apple has landed!");
        }
    }
}


