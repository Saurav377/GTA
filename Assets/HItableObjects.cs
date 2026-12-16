using UnityEngine;

public class HItableObjects : MonoBehaviour
{
    Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnTriggerEnter(Collider collision)
    {
        if (collision.CompareTag("Car"))
        {
            Rigidbody carRb = collision.gameObject.GetComponent<Rigidbody>();

            if (carRb != null && carRb.linearVelocity.magnitude > 4f)
            {
                rb.isKinematic = false;

                gameObject.tag = "HitObject";

                Destroy(gameObject, 10f);
            }
        }
    }
}