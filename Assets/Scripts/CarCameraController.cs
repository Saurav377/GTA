using UnityEngine;
using UnityEngine.EventSystems;

public class CarCameraController : MonoBehaviour
{
    public Transform car;                 // The car to follow
    public float distance = 5f;           // Desired distance behind the car
    public float height = 2f;             // Height above the car
    public float rotationSpeed = 5f;      // Speed of camera rotation
    public float followSpeed = 10f;       // Speed of camera follow smoothness

    public float autoCenterDelay = 2f;    // Time after no mouse input to recenter
    public float autoCenterSpeed = 3f;    // Speed of auto-centering

    public Vector3 centerOffset = new Vector3(0, 2f, -5f);
    private Vector3 defaultCenterOffset;

    public bool isReversing = false;
    private float reverseTimer = 0f;

    public bool isManuallyControlled = false;

    private Vector3 offset;
    private float yaw;
    private float pitch;
    private float idleTime = 0f;

    public float minPitch = -20f;
    public float maxPitch = 60f;

    // === Camera collision settings ===
    [Header("Camera Collision")]
    public LayerMask collisionMask = ~0;        // Exclude car/player layer in inspector
    public float sphereRadius = 0.3f;
    public float minDistance = 1f;
    public float maxDistance = 6f;
    public float safeMargin = 0.1f;
    public float anchorHeight = 1.5f;
    public float occludedShrinkSpeed = 20f;
    public float unoccludedRestoreSpeed = 4f;
    public float collisionSmooth = 12f;
    public bool debugRays = false;

    private float currentDistance;

    private void Start()
    {
        offset = centerOffset;
        defaultCenterOffset = centerOffset;
        currentDistance = distance; // start at desired distance
    }

    public void SetCar(GameObject nearcar)
    {
        car = nearcar.transform;
    }

    private void LateUpdate()
    {
        if (car == null) return;

        HandleReversing();
        HandleMouseRotation();
        FollowCarWithCollision();
        AutoCenterCamera();
    }

    private void FollowCarWithCollision()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 desiredOffset = rotation * offset;
        Vector3 desiredDir = desiredOffset.normalized;

        // Anchor point slightly above car center
        Vector3 anchor = car.position + Vector3.up * anchorHeight;
        float desiredDistance = Mathf.Min(maxDistance, desiredOffset.magnitude);

        // SphereCast for obstructions
        RaycastHit hit;
        bool blocked = Physics.SphereCast(anchor, sphereRadius, desiredDir, out hit,
            desiredDistance + safeMargin, collisionMask, QueryTriggerInteraction.Ignore);

        float targetDistance;
        if (blocked)
        {
            targetDistance = Mathf.Clamp(hit.distance - safeMargin, minDistance, desiredDistance);
            currentDistance = Mathf.MoveTowards(currentDistance, targetDistance, occludedShrinkSpeed * Time.deltaTime);

            if (debugRays)
            {
                Debug.DrawLine(anchor, anchor + desiredDir * hit.distance, Color.red);
                Debug.DrawRay(hit.point, hit.normal, Color.yellow);
            }
        }
        else
        {
            currentDistance = Mathf.MoveTowards(currentDistance, desiredDistance, unoccludedRestoreSpeed * Time.deltaTime);

            if (debugRays)
            {
                Debug.DrawLine(anchor, anchor + desiredDir * desiredDistance, Color.green);
            }
        }

        // Apply position
        Vector3 goalPos = anchor + desiredDir * currentDistance;
        transform.position = Vector3.Lerp(transform.position, goalPos, Time.deltaTime * collisionSmooth);

        // Always look at car center
        transform.LookAt(car.position + Vector3.up * 1f);
    }

    private void HandleMouseRotation()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        if (Mathf.Abs(mouseX) > 0.1f || Mathf.Abs(mouseY) > 0.1f)
        {
            isManuallyControlled = true;
            idleTime = 0f;
            yaw += mouseX * rotationSpeed;
            pitch -= mouseY * rotationSpeed;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
        else
        {
            idleTime += Time.deltaTime;
        }
    }

    private void AutoCenterCamera()
    {
        if (!isReversing && idleTime > autoCenterDelay)
        {
            isManuallyControlled = false;

            yaw = Mathf.LerpAngle(yaw, car.eulerAngles.y, autoCenterSpeed * Time.deltaTime);
            pitch = Mathf.Lerp(pitch, 0, autoCenterSpeed * Time.deltaTime);
        }
    }

    private void HandleReversing()
    {
        Rigidbody carRigidbody = car.GetComponent<Rigidbody>();
        if (carRigidbody == null) return;

        Vector3 carVelocity = carRigidbody.linearVelocity;
        float forwardDot = Vector3.Dot(car.forward, carVelocity.normalized);

        float targetZ = defaultCenterOffset.z;

        if (carVelocity.magnitude > 0.1f && forwardDot < -0.5f)
        {
            reverseTimer += Time.deltaTime;
            if (reverseTimer > 2f)
            {
                isReversing = true;
                targetZ = Mathf.Abs(defaultCenterOffset.z);
            }
        }
        else
        {
            reverseTimer = 0f;
            isReversing = false;
        }

        offset = new Vector3(
            defaultCenterOffset.x,
            defaultCenterOffset.y,
            Mathf.Lerp(offset.z, targetZ, 1.5f * Time.deltaTime)
        );
    }
}
