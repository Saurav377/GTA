using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Effects")]
    public GameObject fireEffect;       // Fire prefab (set inactive at start)
    public GameObject explosionPrefab;  // Explosion prefab

    [Header("Destroyed State")]
    public Material destroyedMaterial;  // Material to apply when destroyed

    private Renderer[] carRenderers;
    private CarController carController;
    private bool isDead = false;
    PlayerHealth playerHealth;
    Rigidbody carRb;
    WantedLevelManager wanted;

    public bool newCar;

    [Header("Explosion Damage")]
    public float explosionRadius = 10f;
    public float npcExplosionForce = 800f;
    public float npcUpwardForce = 300f;

    void Start()
    {
        wanted =FindAnyObjectByType<WantedLevelManager>();
        currentHealth = maxHealth;
        carRb = GetComponent<Rigidbody>();

        // Auto-get CarController from same object
        carController = GetComponent<CarController>();

        // Auto-get all renderers in children
        carRenderers = GetComponentsInChildren<Renderer>();

        if (fireEffect != null)
            fireEffect.SetActive(false); // Hide fire at start
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            currentHealth = 0;
            StartCoroutine(HandleCarDeath());
        }
        wanted.IncreaseWantedLevel(2);
    }

    private IEnumerator HandleCarDeath()
    {
        gameObject.tag = "Untagged";
        
        isDead = true;

        // Start burning
        if (fireEffect != null)
        {
            fireEffect.SetActive(true);
            StartCoroutine(FadeInFire(fireEffect, 3f)); // fade in over 3 sec
        }




        // Wait before explosion
        yield return new WaitForSeconds(5f);

        // Explosion effect
        if (explosionPrefab != null)
        {
            GameObject explosion = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            DamageNearbyNPCs();
            wanted.IncreaseWantedLevel(7);
            if (carController.enabled)
            {
                playerHealth = FindAnyObjectByType<PlayerHealth>();
                playerHealth.TakeDamage(100);
            }
            // Explosion force (outward + upward)
            carRb.AddExplosionForce(1200f, transform.position, 10f, 5f, ForceMode.Impulse);

            // Extra upward force boost to mimic GTA jump
            carRb.AddForce(Vector3.up * 500f, ForceMode.Impulse);
            Destroy(explosion, 5f);
        }

        // Swap to destroyed material
        if (destroyedMaterial != null)
        {
            foreach (Renderer rend in carRenderers)
            {
                Material[] mats = new Material[rend.materials.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = destroyedMaterial;
                }
                rend.materials = mats;
            }
        }

        // Disable CarController, wheels, and wheel meshes
        if (carController != null)
        {
            carController.enabled = false;

            foreach (WheelCollider wc in carController.GetComponentsInChildren<WheelCollider>())
                wc.enabled = false;

            foreach (Transform child in carController.transform)
            {
                if (child.name.ToLower().Contains("wheel"))
                    child.gameObject.SetActive(false);
            }
        }

        // 🔥 Start fading fire after 10 seconds
        if (fireEffect != null)
            StartCoroutine(FadeOutFire(fireEffect.GetComponent<ParticleSystem>(), 10f));
        
    }

    void DamageNearbyNPCs()
    {
        Collider[] hitColliders = Physics.OverlapSphere(
            transform.position,
            explosionRadius
        );

        foreach (Collider hit in hitColliders)
        {
            Vector3 direction = hit.transform.position - transform.position;
            direction.Normalize();

            Vector3 explosionForce =
                direction * npcExplosionForce +
                Vector3.up * npcUpwardForce;

            // NPC DAMAGE
            if (hit.CompareTag("npc"))
            {
                Pedestrians pedestrian = hit.GetComponentInParent<Pedestrians>();

                if (pedestrian != null && !pedestrian.dead)
                {
                    pedestrian.TakeDamage(10, explosionForce);
                }
            }

            // POLICE DAMAGE
            else if (hit.CompareTag("police"))
            {
                PoliceScript cop = hit.GetComponentInParent<PoliceScript>();

                if (cop != null)
                {
                    cop.TakeDamage(10, true, explosionForce);
                }
            }

            else if (hit.CompareTag("Player"))
            {
                PlayerHealth player = hit.GetComponentInParent<PlayerHealth>();

                if (player != null)
                {
                    player.TakeDamage(10);
                    //player.GetComponent<Rigidbody>().AddForce(explosionForce * 8f, ForceMode.Impulse);
                }
            }
        }
    
    }
    private IEnumerator FadeInFire(GameObject fire, float duration)
    {
        ParticleSystem[] systems = fire.GetComponentsInChildren<ParticleSystem>();
        if (systems.Length == 0) yield break;

        // Store target rates for each system
        var targets = new float[systems.Length];
        for (int i = 0; i < systems.Length; i++)
        {
            targets[i] = systems[i].emission.rateOverTime.constant;
            var emission = systems[i].emission;
            emission.rateOverTime = 0f;
            systems[i].Clear();
            systems[i].Play();
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            for (int i = 0; i < systems.Length; i++)
            {
                var emission = systems[i].emission;
                emission.rateOverTime = Mathf.Lerp(0f, targets[i], t);
            }
            yield return null;
        }

        // Snap to full emission at the end
        for (int i = 0; i < systems.Length; i++)
        {
            var emission = systems[i].emission;
            emission.rateOverTime = targets[i];
        }
    }




    private IEnumerator FadeOutFire(ParticleSystem ps, float duration)
    {
        if (ps == null) yield break;

        var emission = ps.emission;
        float startRate = emission.rateOverTime.constant;

        // 🎵 Grab audio (if exists)
        AudioSource audio = fireEffect.GetComponent<AudioSource>();
        float startVolume = audio != null ? audio.volume : 0f;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // 🔥 Fade particles
            emission.rateOverTime = Mathf.Lerp(startRate, 0f, t);

            // 🎵 Fade audio
            if (audio != null)
                audio.volume = Mathf.Lerp(startVolume, 0f, t);

            yield return null;
        }

        // Ensure fully stopped
        emission.rateOverTime = 0f;
        if (audio != null)
        {
            audio.volume = 0f;
            audio.Stop();
        }

        ps.Stop();
        GetComponent<CarAI>().enabled = false;
    }

}
