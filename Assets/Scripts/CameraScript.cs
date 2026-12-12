using UnityEngine;
using UnityEngine.EventSystems;

public class CameraScript : MonoBehaviour
{
    [Header("References")]
    public Transform target;               // Player root
    public Transform aimTarget;            // Aiming pivot (slightly forward of player)
    public Transform spine;                // For ragdoll focus

    [Header("Offsets")]
    public Vector3 defaultOffset = new Vector3(0, 2, -5);
    public Vector3 aimingOffset = new Vector3(0, 2, -1);

    [Header("Rotation")]
    public float sensitivity = 5f;
    public float minPitch = -30f;
    public float maxPitch = 40f;
    public float aimingMinPitch = -10f;
    public float aimingMaxPitch = 20f;

    [Header("Collision")]
    public LayerMask collisionMask = ~0;      // Exclude player layer in inspector
    public float sphereRadius = 0.25f;
    public float minDistance = 0.7f;
    public float maxDistance = 4f;
    public float safeMargin = 0.05f;
    public float anchorHeight = 1.5f;
    public float occludedShrinkSpeed = 25f;
    public float unoccludedRestoreSpeed = 4f;
    public float collisionFollowSmooth = 12f;
    public bool debugRays = false;

    [Header("Runtime")]
    public bool onpc = true;

    private float currentYaw;
    private float currentPitch;
    private float currentDistance;
    private bool isAiming;
    private PlayerMovement player;
    private PlayerHealth playerHealth;
    private Transform currentTarget;

    void Start()
    {
        if (onpc)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        player = target ? target.GetComponentInParent<PlayerMovement>() : null;
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        currentDistance = maxDistance;

        // Initialize camera facing
        currentYaw = target.eulerAngles.y;
        currentPitch = 10f;
    }

    void LateUpdate()
    {
        if (target == null || player == null || playerHealth == null)
            return;

        isAiming = player.isAiming;
        FollowTargetWithCollision();

        if (!IsPointerOverUI())
            RotateCamera();
    }

    private void FollowTargetWithCollision()
    {
        // Pick what to look at
        if (playerHealth.isDead && spine != null)
            currentTarget = spine;
        else
            currentTarget = isAiming ? aimTarget : target;

        // Choose the right offset
        Vector3 baseOffset = playerHealth.isDead
            ? defaultOffset
            : (isAiming ? aimingOffset : defaultOffset);

        // Build desired offset & direction
        Quaternion rot = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 desiredOffset = rot * baseOffset;
        Vector3 desiredDir = desiredOffset.normalized;
        float desiredDist = Mathf.Min(maxDistance, desiredOffset.magnitude);

        // Anchor at chest height
        Vector3 anchor = currentTarget.position + Vector3.up * anchorHeight;

        // SphereCast for obstructions
        RaycastHit hit;
        bool blocked = Physics.SphereCast(
            anchor,
            sphereRadius,
            desiredDir,
            out hit,
            desiredDist + safeMargin,
            collisionMask,
            QueryTriggerInteraction.Ignore
        );

        // Adjust distance smoothly
        if (blocked)
        {
            float targetDist = Mathf.Clamp(hit.distance - safeMargin, minDistance, desiredDist);
            currentDistance = Mathf.MoveTowards(currentDistance, targetDist, occludedShrinkSpeed * Time.deltaTime);

            if (debugRays)
            {
                Debug.DrawLine(anchor, anchor + desiredDir * hit.distance, Color.red);
                Debug.DrawRay(hit.point, hit.normal, Color.yellow);
            }
        }
        else
        {
            currentDistance = Mathf.MoveTowards(currentDistance, desiredDist, unoccludedRestoreSpeed * Time.deltaTime);

            if (debugRays)
                Debug.DrawLine(anchor, anchor + desiredDir * desiredDist, Color.green);
        }

        // Move camera
        Vector3 goalPos = anchor + desiredDir * currentDistance;
        transform.position = Vector3.Lerp(transform.position, goalPos, Time.deltaTime * collisionFollowSmooth);

        // Apply your yaw/pitch exactly, rather than LookAt
        Quaternion targetRot = Quaternion.Euler(currentPitch, currentYaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * collisionFollowSmooth);
    }

    private void RotateCamera()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        currentYaw += mouseX;
        currentPitch -= mouseY;

        if (isAiming)
            currentPitch = Mathf.Clamp(currentPitch, aimingMinPitch, aimingMaxPitch);
        else
            currentPitch = Mathf.Clamp(currentPitch, minPitch, maxPitch);
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null &&
               EventSystem.current.IsPointerOverGameObject();
    }
}
