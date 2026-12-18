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
    public Transform aimTransform;
    public LayerMask aimLayerMask;
    private bool isAiming = false;
    private float nextFireTime = 0f;

    private Animator animator;
    public Animation pistolGun, akGun;
    public GameObject crosshair;

    [Header("Effects")]
    public GameObject bloodParticlePrefab;

    [Header("Raycasting")]
    public float raycastDistance = 100f;
    private bool targetDetected = false;
    private Image crosshairImage;
    private GameObject currentTarget;
    public PlayerMovement player;
    public bool headshot;

    [Header("Pedestrian Detection")]
    public float alertRadius = 15f;
    public bool onpc;
    private bool isShootButtonHeld = false;
    WantedLevelManager wanted;

    [Header("Weapon Settings")]
    public int weapon = 0; // 0 = Pistol, 1 = AK47, 2 = Chainsaw

    [Header("Weapon Effects")]
    public ParticleSystem pistolMuzzleFlash;
    public ParticleSystem ak47MuzzleFlash;

    public AudioSource pistolAudio;
    public AudioSource ak47Audio;

    [Header("Weapon Objects")]
    public GameObject pistol;
    public GameObject ak;
    public GameObject chainsaw;
    private WeaponWheel wheel;

    private bool isAttacking = false;

    void Start()
    {
        animator = GetComponent<Animator>();
        crosshairImage = crosshair.GetComponent<Image>();
        wanted = FindAnyObjectByType<WantedLevelManager>();
        wheel = FindAnyObjectByType<WeaponWheel>();

        UpdateWeaponSettings();
    }

    void Update()
    {
        HandleWeaponSwitch();

        // Chainsaw
        if (weapon == 2)
        {
            HandleChainsaw();
            return;
        }

        // Pistol and AK47
        isAiming = player.isAiming;

        HandleAiming();
        HandleShooting();

        if (isAiming)
        {
            CheckForTarget();
        }

        if (isShootButtonHeld && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    public void UpdateWeaponSettings()
    {
        // Reset attacking state
        isAttacking = false;
        animator.SetBool("isAttacking", false);

        switch (weapon)
        {
            case 0: // Pistol
                fireRate = 0.5f;

                pistol.SetActive(true);
                ak.SetActive(false);
                chainsaw.SetActive(false);

                animator.SetInteger("Weapon", 0);
                player.aimPitchOffset = 0;
                player.isMelee = false;

                break;

            case 1: // AK47
                fireRate = 0.1f;

                pistol.SetActive(false);
                ak.SetActive(true);
                chainsaw.SetActive(false);

                animator.SetInteger("Weapon", 1);
                player.aimPitchOffset = 30;
                player.isMelee = false;

                break;

            case 2: // Chainsaw
                pistol.SetActive(false);
                ak.SetActive(false);
                chainsaw.SetActive(true);

                animator.SetInteger("Weapon", 2);

                // Chainsaw doesn't use aiming
                crosshair.SetActive(false);
                player.isMelee = true;

                break;
        }
    }

    void HandleWeaponSwitch()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");

        if (scroll > 0f)
        {
            weapon++;

            if (weapon > 2)
                weapon = 0;

            UpdateWeaponSettings();
            wheel.UpdateWeapon(weapon);

            Debug.Log("Weapon: " + weapon);
        }
        else if (scroll < 0f)
        {
            weapon--;

            if (weapon < 0)
                weapon = 2;

            UpdateWeaponSettings();
            wheel.UpdateWeapon(weapon);

            Debug.Log("Weapon: " + weapon);
        }

        
    }

    // ---------------- CHAINSaw ----------------

    void HandleChainsaw()
    {
        bool attacking = false;

        if (onpc)
        {
            attacking = Input.GetMouseButton(0) && !IsPointerOverUI();
        }
        else
        {
            attacking = isShootButtonHeld;
        }

        if (attacking != isAttacking)
        {
            isAttacking = attacking;

            animator.SetBool("isAttacking", isAttacking);

            if (isAttacking)
            {
                Debug.Log("Is Attacking");
            }
        }
    }

    // ---------------- AIMING ----------------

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

    // ---------------- SHOOTING ----------------

    void HandleShooting()
    {
        if (onpc)
        {
            if (isAiming && Input.GetMouseButton(0) &&
                Time.time >= nextFireTime && !IsPointerOverUI())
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
        Vector3 rayDirection = bulletSpawnPoint.forward;
        Vector3 rayStart = bulletSpawnPoint.position;

        if (Physics.Raycast(rayStart, rayDirection, out hit, raycastDistance, ~0))
        {
            Debug.Log("Hit: " + hit.collider.name);

            if (hit.collider.CompareTag("npc") ||
                hit.collider.CompareTag("npc_head"))
            {
                Pedestrians pedestrian =
                    hit.collider.GetComponentInParent<Pedestrians>();

                if (pedestrian != null)
                {
                    pedestrian.TakeDamage(
                        hit.collider.CompareTag("npc_head") ? 10 : 1,
                        rayDirection);
                }

                SpawnBlood(hit);
            }

            else if (hit.collider.CompareTag("police") ||
                     hit.collider.CompareTag("police_head"))
            {
                PoliceScript cop =
                    hit.collider.GetComponentInParent<PoliceScript>();

                if (cop != null)
                {
                    cop.TakeDamage(
                        hit.collider.CompareTag("police_head") ? 100 : 10,
                        hit.collider.CompareTag("police_head"),
                        rayDirection);
                }

                SpawnBlood(hit);
            }

            else if (hit.collider.CompareTag("Car"))
            {
                CarHealth car =
                    hit.collider.GetComponentInParent<CarHealth>();

                if (car != null)
                {
                    car.TakeDamage(10);
                }
            }
        }

        AlertNearbyPedestrians();
    }

    void PlayWeaponEffects()
    {
        switch (weapon)
        {
            case 0:
                if (pistolMuzzleFlash != null)
                    pistolMuzzleFlash.Play();

                if (pistolAudio != null)
                    pistolAudio.Play();

                if (pistolGun != null)
                    pistolGun.Play();

                break;

            case 1:
                if (ak47MuzzleFlash != null)
                    ak47MuzzleFlash.Play();

                if (ak47Audio != null)
                    ak47Audio.Play();

                if (akGun != null)
                    akGun.Play();

                break;
        }
    }

    void SpawnBlood(RaycastHit hit)
    {
        if (bloodParticlePrefab != null)
        {
            GameObject bloodEffect = Instantiate(
                bloodParticlePrefab,
                hit.point,
                Quaternion.LookRotation(hit.normal));

            Destroy(bloodEffect, 0.5f);
        }
    }

    void AlertNearbyPedestrians()
    {
        Collider[] hitColliders =
            Physics.OverlapSphere(transform.position, alertRadius, aimLayerMask);

        foreach (Collider collider in hitColliders)
        {
            Pedestrians pedestrian =
                collider.GetComponentInParent<Pedestrians>();

            if (pedestrian != null && !pedestrian.dead)
            {
                pedestrian.OnHeardShooting(transform.position);
            }
        }
    }

    void CheckForTarget()
    {
        RaycastHit hit;

        Vector3 rayDirection = bulletSpawnPoint.forward;
        Vector3 rayStart = bulletSpawnPoint.position;

        Debug.DrawRay(rayStart, rayDirection * raycastDistance, Color.red);

        if (Physics.Raycast(rayStart, rayDirection, out hit, raycastDistance, ~0))
        {
            if (hit.collider.CompareTag("npc") ||
                hit.collider.CompareTag("npc_head") ||
                hit.collider.CompareTag("police") ||
                hit.collider.CompareTag("police_head"))
            {
                currentTarget = hit.collider.gameObject;

                crosshairImage.color = Color.red;
                targetDetected = true;

                headshot = hit.collider.CompareTag("npc_head") ||
                           hit.collider.CompareTag("police_head");
            }
            else
            {
                ResetCrosshair();
            }
        }
        else
        {
            ResetCrosshair();
        }
    }

    void ResetCrosshair()
    {
        headshot = false;
        crosshairImage.color = Color.white;
        targetDetected = false;
    }

    // ---------------- SHOOT BUTTON ----------------

    public void OnShootButtonDown()
    {
        isShootButtonHeld = true;
    }

    public void OnShootButtonUp()
    {
        isShootButtonHeld = false;
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current != null)
        {
            return EventSystem.current.IsPointerOverGameObject();
        }

        return false;
    }
}