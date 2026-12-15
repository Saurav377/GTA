using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class PlayerShooting : MonoBehaviour
{
    [Header("Shooting Settings")]
    public GameObject bulletPrefab;
    public Transform bulletSpawnPoint;
    public float bulletSpeed = 20f;
    public float fireRate = 0.1f;

    [Header("Aiming Settings")]
    public Transform aimTransform; // The camera or crosshair's aiming target
    public LayerMask aimLayerMask;
    private bool isAiming = false;
    private float nextFireTime = 0f;

    private Animator animator;
    public Animation pistolGun, akGun;
    public GameObject crosshair;

    [Header("Effects")]
    public GameObject bloodParticlePrefab; // Reference to the blood particle prefab

    [Header("Raycasting")]
    public float raycastDistance = 100f; // Raycast distance
    private bool targetDetected = false;
    private Image crosshairImage;
    private GameObject currentTarget;
    public PlayerMovement player;
    public bool headshot;

    [Header("Pedestrian Detection")]
    public float alertRadius = 15f; // Radius to notify nearby pedestrians of shooting
    public bool onpc;
    private bool isShootButtonHeld = false;
    WantedLevelManager wanted;

    [Header("Weapon Settings")]
    public int weapon = 0; // 0 = Pistol, 1 = AK47


    [Header("Weapon Effects")]
    public ParticleSystem pistolMuzzleFlash;
    public ParticleSystem ak47MuzzleFlash;

    public AudioSource pistolAudio;
    public AudioSource ak47Audio;
    public GameObject pistol, ak;

    void Start()
    {
        animator = GetComponent<Animator>();
        crosshairImage = crosshair.GetComponent<Image>();
        wanted = FindAnyObjectByType<WantedLevelManager>();
        UpdateWeaponSettings();
    }

    void Update()
    {
        isAiming = player.isAiming;
        HandleAiming();
        HandleShooting();
        HandleWeaponSwitch();

        if (isAiming)
        {
            CheckForTarget(); // Raycast to check for target in front of the player
        }

        if (isShootButtonHeld && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    void UpdateWeaponSettings()
    {
        switch (weapon)
        {
            case 0: // Pistol
                fireRate = 0.5f;
                ak.SetActive(false);
                pistol.SetActive(true);
                animator.SetInteger("Weapon", 0);
                player.aimPitchOffset = 0;
                break;

            case 1: // AK47
                fireRate = 0.1f;
                pistol.SetActive(false);
                ak.SetActive(true);
                animator.SetInteger("Weapon", 1);
                player.aimPitchOffset = 30;
                break;
        }
    }

    void HandleWeaponSwitch()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll > 0f)
        {
            weapon++;

            if (weapon > 1)
                weapon = 0;

            UpdateWeaponSettings();
            Debug.Log("Weapon: " + (weapon == 0 ? "Pistol" : "AK47"));
        }
        else if (scroll < 0f)
        {
            weapon--;

            if (weapon < 0)
                weapon = 1;

            UpdateWeaponSettings();
            Debug.Log("Weapon: " + (weapon == 0 ? "Pistol" : "AK47"));
        }
    }


    void HandleAiming()
    {
        if (isAiming)
        {
            crosshair.SetActive(true);
        }
        else
        {
            crosshair.SetActive(false);
        }
    }

    void HandleShooting()
    {
        if (onpc) { 
        // For desktop, use mouse input and check if the pointer is not over UI
        if (isAiming && Input.GetMouseButton(0) && Time.time >= nextFireTime && !IsPointerOverUI())
        {
            Shoot();
            nextFireTime = Time.time + fireRate;

        }
        }
    }


    void Shoot()
    {
        if (!isAiming) return;

        PlayWeaponEffects();
        wanted.IncreaseWantedLevel(1);

        RaycastHit hit;
        Vector3 rayDirection = bulletSpawnPoint.transform.forward;
        Vector3 rayStart = bulletSpawnPoint.position;

        if (Physics.Raycast(rayStart, rayDirection, out hit, raycastDistance, ~0)) // hit everything
        {
            Debug.Log("Hit: " + hit.collider.name);

            // --- Pedestrian ---
            if (hit.collider.CompareTag("npc") || hit.collider.CompareTag("npc_head"))
            {
                Pedestrians pedestrian = hit.collider.GetComponentInParent<Pedestrians>();
                if (pedestrian != null)
                {
                    pedestrian.TakeDamage(hit.collider.CompareTag("npc_head") ? 10 : 1, rayDirection);
                }
                SpawnBlood(hit);
            }

            // --- Police ---
            else if (hit.collider.CompareTag("police") || hit.collider.CompareTag("police_head"))
            {
                PoliceScript cop = hit.collider.GetComponentInParent<PoliceScript>();
                if (cop != null)
                {
                    cop.TakeDamage(hit.collider.CompareTag("police_head") ? 100 : 10,
                                   hit.collider.CompareTag("police_head"), rayDirection);
                }
                SpawnBlood(hit);
            }

            // --- Car ---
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

        // Notify pedestrians after shooting
        AlertNearbyPedestrians();
    }

    void PlayWeaponEffects()
    {
        switch (weapon)
        {
            case 0: // Pistol
                if (pistolMuzzleFlash != null)
                    pistolMuzzleFlash.Play();

                if (pistolAudio != null)
                    pistolAudio.Play();
                if (pistolGun != null)
                {
                    pistolGun.Play();
                }
                break;

            case 1: // AK47
                if (ak47MuzzleFlash != null)
                    ak47MuzzleFlash.Play();

                if (ak47Audio != null)
                    ak47Audio.Play();
                if (akGun != null)
                {
                    akGun.Play();
                }
                break;
        }
    }

    void SpawnBlood(RaycastHit hit)
    {
        if (bloodParticlePrefab != null)
        {
            GameObject bloodEffect = Instantiate(bloodParticlePrefab, hit.point, Quaternion.LookRotation(hit.normal));
            Destroy(bloodEffect, 0.5f);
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


    void CheckForTarget()
    {
        RaycastHit hit;
        Vector3 rayDirection = bulletSpawnPoint.transform.TransformDirection(Vector3.forward);
        Vector3 rayStart = bulletSpawnPoint.position;

        Debug.DrawRay(rayStart, rayDirection * raycastDistance, Color.red);

        if (Physics.Raycast(rayStart, rayDirection, out hit, raycastDistance, ~0)) // hit everything
        {
            if (hit.collider.CompareTag("npc") || hit.collider.CompareTag("npc_head") ||
                hit.collider.CompareTag("police") || hit.collider.CompareTag("police_head"))
            {
                if (!targetDetected)
                {
                    currentTarget = hit.collider.gameObject;
                    crosshairImage.color = Color.red;
                    targetDetected = true;
                }

                // headshot detection
                headshot = hit.collider.CompareTag("npc_head") || hit.collider.CompareTag("police_head");
            }
            else
            {
                // ✅ Ray hit something else (wall, ground, car, etc.)
                if (targetDetected)
                {
                    ResetCrosshair();
                }
            }
        }
        else
        {
            // ✅ Ray hit nothing at all
            if (targetDetected)
            {
                ResetCrosshair();
            }
        }
    }

    void ResetCrosshair()
    {
        headshot = false;
        crosshairImage.color = Color.white;
        targetDetected = false;
    }


    // Called when the shoot button is pressed
    public void OnShootButtonDown()
    {
        isShootButtonHeld = true;
    }

    // Called when the shoot button is released
    public void OnShootButtonUp()
    {
        isShootButtonHeld = false;
    }


    private bool IsPointerOverUI()
    {
        // Check if the pointer (touch/mouse) is over a UI element
        if (EventSystem.current != null)
        {
            return EventSystem.current.IsPointerOverGameObject();
        }
        return false;
    }
}
