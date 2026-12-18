using UnityEngine;
using UnityEngine.UIElements;

public class ChainsawScript : MonoBehaviour
{
    [Header("Idle Transform")]
    public Vector3 idlePosition = new Vector3(-0.057f, 0.47f, 0.123f);
    public Vector3 idleRotation = new Vector3(0.595f, -73.662f, 78.365f);

    [Header("Attack Transform")]
    public Vector3 attackPosition = new Vector3(-0.25f, 0.399f, -0.048f);
    public Vector3 attackRotation = new Vector3(15.283f, -46.555f, 124.883f);

    [Header("Settings")]
    public float transitionSpeed = 8f;

    [Header("Audio")]
    public AudioSource audioSource;
    public float idlePitch = 0.6f;
    public float attackPitch = 1f;


    private float nextBloodSpawnTime;

    private bool isAttacking;

    [Header("Blood Effects")]
    public GameObject bloodParticlePrefab;
    public int bloodParticleCount = 5;

    private float carDamageTimer;
    public float carDamageInterval = 1f;


    void Start()
    {
        transform.localPosition = idlePosition;
        transform.localEulerAngles = idleRotation;

        if (audioSource != null)
            audioSource.pitch = idlePitch;
    }

    void Update()
    {
        isAttacking = Input.GetMouseButton(0);

        Vector3 targetPosition = isAttacking ? attackPosition : idlePosition;
        Vector3 targetRotation = isAttacking ? attackRotation : idleRotation;

        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            targetPosition,
            Time.deltaTime * transitionSpeed
        );

        transform.localRotation = Quaternion.Lerp(
            transform.localRotation,
            Quaternion.Euler(targetRotation),
            Time.deltaTime * transitionSpeed
        );

        if (audioSource != null)
        {
            float targetPitch = isAttacking ? attackPitch : idlePitch;

            audioSource.pitch = Mathf.Lerp(
                audioSource.pitch,
                targetPitch,
                Time.deltaTime * transitionSpeed
            );
        }

       
    }


    private void OnTriggerEnter(Collider other)
    {
        if (!isAttacking) return;

        if (other.CompareTag("npc") || other.CompareTag("npc_head"))
        {
            Pedestrians pedestrian = other.GetComponentInParent<Pedestrians>();

            if (pedestrian != null && !pedestrian.dead)
            {
                pedestrian.TakeDamage(10, Vector3.zero);

                for (int i = 0; i < bloodParticleCount; i++)
                {
                    if (bloodParticlePrefab != null)
                    {
                        Vector3 spawnPosition = other.ClosestPoint(transform.position);

                        Vector3 randomOffset = Random.insideUnitSphere * 0.15f;

                        Instantiate(
                            bloodParticlePrefab,
                            spawnPosition + randomOffset,
                            Random.rotation
                        );
                    }
                }
            }
        }

        else if (other.CompareTag("police") ||
                     other.CompareTag("police_head"))
        {
            PoliceScript cop =
                other.GetComponentInParent<PoliceScript>();

            if (cop != null)
            {
                cop.TakeDamage(10, true, Vector3.zero);
            }

            for (int i = 0; i < bloodParticleCount; i++)
            {
                if (bloodParticlePrefab != null)
                {
                    Vector3 spawnPosition = other.ClosestPoint(transform.position);

                    Vector3 randomOffset = Random.insideUnitSphere * 0.15f;

                    Instantiate(
                        bloodParticlePrefab,
                        spawnPosition + randomOffset,
                        Random.rotation
                    );
                }
            }

        }


    }

    private void OnTriggerStay(Collider other)
    {
        if (!isAttacking) return;

        if (other.CompareTag("Car"))
        {
            carDamageTimer += Time.deltaTime;

            if (carDamageTimer >= carDamageInterval)
            {
                CarHealth carHealth = other.GetComponentInParent<CarHealth>();

                if (carHealth != null)
                {
                    carHealth.TakeDamage(20);
                }

                carDamageTimer = 0f;
            }
        }
    }
}