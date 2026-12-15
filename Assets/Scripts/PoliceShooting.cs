using UnityEngine;

public class PoliceShooting : MonoBehaviour
{
    [Header("Shooting")]
    public Transform firePoint;       // where bullet spawns (police gun muzzle)
    public float bulletSpeed = 20f;   // speed of bullet prefab
    [Range(0, 100)] public int accuracy = 80; // accuracy percentage
    public float fireCooldown = 1f;   // delay between shots

    private float lastFireTime = 0f;

    [Header("Effects")]
    public ParticleSystem muzzleFlash; // muzzle flash effect
    public AudioSource gunshotAudio;   // gunshot audio source
    public GameObject bloodEffectPrefab; // prefab for blood splash
    public float alertRadius = 20f;
    public LayerMask aimLayerMask;

    public void Shoot()
    {
        if (Time.time - lastFireTime < fireCooldown) return; // cooldown
        lastFireTime = Time.time;

        // --- Find nearest player collider ---
        GameObject[] playerParts = GameObject.FindGameObjectsWithTag("Player");
        if (playerParts.Length == 0) return;

        Transform nearestPart = null;
        float minDist = Mathf.Infinity;

        foreach (GameObject part in playerParts)
        {
            float dist = Vector3.Distance(firePoint.position, part.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearestPart = part.transform;
            }
        }

        if (nearestPart == null) return;

        // Direction towards nearest player part
        Vector3 shootDir = (nearestPart.position - firePoint.position).normalized;

        // --- Accuracy check ---
        bool willHit = Random.Range(0, 100) < accuracy;
        if (!willHit)
        {
            shootDir = Quaternion.Euler(
                Random.Range(-10f, 10f),
                Random.Range(-10f, 10f),
                0f) * shootDir;
        }

        // --- Raycast shot ---
        Ray ray = new Ray(firePoint.position, shootDir);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f))
        {
            Debug.DrawRay(firePoint.position, shootDir * hit.distance, Color.red, 1f);
            Debug.Log("Police shot hit: " + hit.collider.name + " (tag: " + hit.collider.tag + ")");

            if (hit.collider.CompareTag("Player"))
            {
                Debug.Log("Player was hit!");

                // Spawn blood effect at hit point
                if (bloodEffectPrefab != null)
                {
                    GameObject blood = Instantiate(
                        bloodEffectPrefab,
                        hit.point,
                        Quaternion.LookRotation(hit.normal) // orient splash outward from surface
                    );
                    Destroy(blood, 2f); // clean up blood effect after 2 seconds
                }

                // Apply damage
                PlayerHealth playerHealth = hit.collider.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(10);
                    Debug.Log("Damage applied!");
                    AlertNearbyPedestrians();
                }
            }
            else if (hit.collider.CompareTag("Car"))
            {
                Debug.Log("Car hit!");
                CarHealth car = hit.collider.GetComponentInParent<CarHealth>();
                if (car != null)
                {
                    car.TakeDamage(10);
                }
            }
        }
        else
        {
            Debug.DrawRay(firePoint.position, shootDir * 100f, Color.green, 1f);
            Debug.Log("Police shot missed.");
            AlertNearbyPedestrians();
        }


        // --- Muzzle flash effect ---
        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

        // --- Gunshot audio ---
        if (gunshotAudio != null && gunshotAudio.clip != null)
        {
            gunshotAudio.PlayOneShot(gunshotAudio.clip);
        }
    }
    void AlertNearbyPedestrians()
    {
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, alertRadius, aimLayerMask);

        foreach (Collider collider in hitColliders)
        {
            Pedestrians pedestrian = collider.GetComponentInParent<Pedestrians>();
            if (pedestrian != null && !pedestrian.dead)
            {
                pedestrian.OnHeardShooting(transform.position);
            }
        }
    }
}
