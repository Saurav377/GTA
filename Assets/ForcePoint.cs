using UnityEngine;

public class ForcePoint : MonoBehaviour
{
    [Header("Force Settings")]
    public bool pushUpward;
    public float forceStrength = 500f;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("police") &&
            !other.CompareTag("police_head") &&
            !other.CompareTag("npc") &&
            !other.CompareTag("npc_head"))
        {
            return;
        }

        Rigidbody rb = other.attachedRigidbody;

        if (rb == null) return;

        Vector3 forceDirection = pushUpward ? Vector3.up : Vector3.down;

        rb.AddForce(forceDirection * forceStrength, ForceMode.Impulse);
    }
}