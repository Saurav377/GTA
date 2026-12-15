using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public class PoliceScript : MonoBehaviour
{
    [Header("AI Settings")]
    public float gunWalkRange = 5f;
    public float gunAimRange = 2.5f; // default from inspector
    public float runSpeed = 5f;
    public float walkSpeed = 2f;

    private float defaultGunAimRange; // store original editor value

    private NavMeshAgent agent;
    private Animator anim;
    private Transform player;
    private PoliceShooting shooter;
    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;

    private bool isShooting = false;
    private bool hasTriggeredShooting = false;
    private bool bustedPrinted = false; // prevent repeating busted logs
    private float idleTimer = 0f;       // track idle time in aim range

    [Header("Health")]
    public int health = 100;
    public bool isDead = false;
    public GameObject bloodSplash;
    CapsuleCollider carHit;
    WantedLevelManager wanted;

    void Start()
    {
        wanted=FindAnyObjectByType<WantedLevelManager>();
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        shooter = GetComponent<PoliceShooting>();
        playerHealth = FindAnyObjectByType<PlayerHealth>();
        playerMovement = FindAnyObjectByType<PlayerMovement>();
        carHit = GetComponent<CapsuleCollider>();

        defaultGunAimRange = gunAimRange; // save original inspector value

        GameObject playerObj = GameObject.Find("Player");
        if (playerObj != null) player = playerObj.transform;
        else Debug.LogError("Player not found! Must be named 'Player'");
    }

    void Update()
    {
        if (isDead || player == null || playerHealth.isDead) return;

        float distance = Vector3.Distance(transform.position, player.position);

        anim.SetBool("isGunWalking", false);
        anim.SetBool("isGunAiming", false);

        // --- Chase ---
        if (distance > gunWalkRange)
        {
            agent.isStopped = false;
            agent.speed = runSpeed;
            agent.SetDestination(player.position);
            isShooting = false;
            idleTimer = 0f; // reset idle timer when outside
        }
        // --- Gun Walk ---
        else if (distance > gunAimRange)
        {
            agent.isStopped = false;
            agent.speed = walkSpeed;
            agent.SetDestination(player.position);
            SmoothLookAt(player.position);

            anim.SetBool("isGunWalking", true);

            if (isShooting) shooter.Shoot();
            idleTimer = 0f; // reset idle timer
        }
        // --- Gun Aim ---
        else
        {
            agent.isStopped = true;
            SmoothLookAt(player.position);
            anim.SetBool("isGunAiming", true);

            if (!hasTriggeredShooting)
            {
                // Reduce aim range until triggered
                gunAimRange = 2f;

                if (playerMovement.IsMoving())
                {
                    hasTriggeredShooting = true;
                    gunAimRange = defaultGunAimRange; // restore editor value
                    Debug.Log("Player moved! Shooting unlocked.");
                }
                else
                {
                    // Player is idle inside restricted aim range
                    idleTimer += Time.deltaTime;
                    if (idleTimer >= 3f && !bustedPrinted)
                    {
                        bustedPrinted = true;
                        playerHealth.Busted();
                    }
                }
            }
            else
            {
                // Already triggered -> normal shooting
                shooter.Shoot();
            }
        }

        // Car hit logic
        if (playerMovement.enabled) carHit.enabled = false;
        else carHit.enabled = true;

    }

    void SmoothLookAt(Vector3 targetPos)
    {
        Vector3 direction = (targetPos - transform.position).normalized;
        direction.y = 0f;
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f);
        }
    }

    public void TakeDamage(int damage, bool headshot = false, Vector3 hitDirection = default)
    {
        if (isDead) return;

        int finalDamage = damage;
        if (headshot) finalDamage *= 5;

        health -= finalDamage;

        if (health <= 0)
            Die(hitDirection);
    }

    void Die(Vector3 hitDirection = default)
    {
        if (isDead) return;

        wanted.IncreaseWantedLevel(13);
        wanted.DecreaseCopCount();

        isDead = true;

        agent.isStopped = true;
        agent.enabled = false;

        if (shooter != null)
            shooter.enabled = false;

        anim.enabled = false;

        Rigidbody[] ragdollRigidbodies = GetComponentsInChildren<Rigidbody>();
        Collider[] ragdollColliders = GetComponentsInChildren<Collider>();

        foreach (Rigidbody rb in ragdollRigidbodies)
        {
            rb.isKinematic = false;

            if (hitDirection != Vector3.zero)
            {
                rb.AddForce(hitDirection.normalized * 8f, ForceMode.Impulse);
            }
        }

        foreach (Collider col in ragdollColliders)
        {
            if (col.gameObject != this.gameObject)
                col.enabled = true;
        }

        SetLayerRecursively(gameObject, "dead");

        Destroy(gameObject, 5f);
    }

    private void SetLayerRecursively(GameObject obj, string layer)
    {
        obj.layer = LayerMask.NameToLayer(layer);
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    void OnTriggerEnter(Collider collision)
    {
        if (collision.gameObject.tag == "Car")
        {
            Rigidbody carRb = collision.gameObject.GetComponent<Rigidbody>();
            if (carRb != null && carRb.linearVelocity.magnitude > 4f)
            {
                GameObject blood = Instantiate(bloodSplash, transform.position, transform.rotation);
                Destroy(blood, 0.5f);
                health = 0;
                Die();
            }
        }
    }

    
}
