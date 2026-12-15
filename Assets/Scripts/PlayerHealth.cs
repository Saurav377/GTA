using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    [Header("UI")]
    public Slider healthSlider;
    public float smoothSpeed = 5f;

    private Animator animator;
    private PlayerMovement movementScript;
    private EnterCar enterCarScript;

    private float targetHealth;

    public bool isDead = false;

    [Header("Death Effect")]
    public Volume deathVolume;         // Assign in Inspector
    public float fadeSpeed = 1f;       // How fast the effect fades in

    private float targetVolumeWeight = 0f;
    public GameObject wastedScreen, bustedScreen;

    void Start()
    {
        isDead = false;
        currentHealth = maxHealth;
        targetHealth = currentHealth;

        animator = GetComponent<Animator>();
        movementScript = GetComponent<PlayerMovement>();
        enterCarScript = GetComponent<EnterCar>();

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        SetRagdoll(false);

        if (deathVolume != null)
            deathVolume.weight = 0f; // start off
    }

    void Update()
    {
        if (healthSlider != null)
        {
            healthSlider.value = Mathf.Lerp(healthSlider.value, targetHealth, Time.deltaTime * smoothSpeed);
        }

        // Smoothly fade post-process effect
        if (deathVolume != null)
        {
            deathVolume.weight = Mathf.MoveTowards(
                deathVolume.weight,
                targetVolumeWeight,
                fadeSpeed * Time.unscaledDeltaTime  // use unscaled time so slowdown doesn't break it
            );
        }
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        targetHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        Debug.Log("Player Health: " + currentHealth);

        if (currentHealth <= 0 && !isDead)
        {
            Die();
        }
    }

    void Die()
    {
        Debug.Log("Player is Dead!");
        isDead = true;

        Time.timeScale = 0.1f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;

        if (movementScript != null) movementScript.enabled = false;
        if (enterCarScript != null) enterCarScript.enabled = false;
        if (animator != null) animator.enabled = false;

        SetRagdoll(true);

        // Trigger fade-in effect
        targetVolumeWeight = 1f;
        StartCoroutine(WastedScreen());
    }

    private void SetRagdoll(bool state)
    {
        Rigidbody[] rigidbodies = GetComponentsInChildren<Rigidbody>();

        foreach (Rigidbody rb in rigidbodies)
        {
            if (rb.gameObject == this.gameObject) continue;
            rb.isKinematic = !state;
        }
    }

    public void Busted()
    {
        Time.timeScale = 0.1f;
        if (movementScript != null) movementScript.enabled = false;
        if (enterCarScript != null) enterCarScript.enabled = false;
        targetVolumeWeight = 1f;
        StartCoroutine(BustedScreen());
    }

    IEnumerator WastedScreen()
    {
        healthSlider.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(2.5f);
        wastedScreen.SetActive(true);
        yield return new WaitForSecondsRealtime(2.5f);
        Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        SceneManager.LoadScene("SampleScene");
    }

    IEnumerator BustedScreen()
    {
        healthSlider.gameObject.SetActive(false);
        yield return new WaitForSecondsRealtime(2.5f);
        bustedScreen.SetActive(true);
        yield return new WaitForSecondsRealtime(2.5f);
        Time.timeScale = 1f;
        SceneManager.LoadScene("SampleScene");
    }
}
