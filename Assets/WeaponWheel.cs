using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WeaponWheel : MonoBehaviour
{
    public GameObject wheel;
    public Image[] weaponSlots;

    public float slowMotionScale = 0.1f;

    private int selectedWeapon = 0;
    private bool isOpen;

    public RectTransform selectedBorder;

    public string[] weaponNames;
    public TMP_Text weaponNameText;

    private PlayerShooting playerShooting;

    void Start()
    {
        wheel.SetActive(false);
        playerShooting = FindAnyObjectByType<PlayerShooting>();
        selectedWeapon = playerShooting.weapon;
        UpdateHighlights();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            Debug.Log("TAB PRESSED");
            OpenWheel();
        }

        if (Input.GetKey(KeyCode.Tab) && isOpen)
        {
            SelectWeapon();
        }

        if (Input.GetKeyUp(KeyCode.Tab) && isOpen)
        {
            CloseWheel();
        }
    }

    void OpenWheel()
    {
        isOpen = true;

        // Restore currently equipped weapon
        selectedWeapon = playerShooting.weapon;

        UpdateHighlights();

        wheel.SetActive(true);

        Time.timeScale = slowMotionScale;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Confined;
    }

    void CloseWheel()
    {
        isOpen = false;

        wheel.SetActive(false);

        Time.timeScale = 1f;

        Cursor.lockState = CursorLockMode.Locked;

        if (selectedWeapon >= 0)
        {
            // Equip selected weapon here
            Debug.Log("Selected Weapon: " + selectedWeapon);
        }
    }

    void SelectWeapon()
    {
        Vector2 center = wheel.GetComponent<RectTransform>().position;
        Vector2 mousePosition = Input.mousePosition;

        Vector2 mouseDirection = mousePosition - center;

        if (mouseDirection.magnitude < 50f)
            return;

        mouseDirection.Normalize();

        float highestDot = 0.5f;
        selectedWeapon = -1;

        for (int i = 0; i < weaponSlots.Length; i++)
        {
            Vector2 weaponDirection =
                (Vector2)weaponSlots[i].rectTransform.position - center;

            weaponDirection.Normalize();

            float dot = Vector2.Dot(mouseDirection, weaponDirection);

            if (dot > highestDot)
            {
                highestDot = dot;
                selectedWeapon = i;
                playerShooting.weapon = selectedWeapon;
                playerShooting.UpdateWeaponSettings();
            }
        }

        UpdateHighlights();
    }

    void UpdateHighlights()
    {
        if (selectedWeapon < 0)
        {
            selectedBorder.gameObject.SetActive(false);
            weaponNameText.text = "";
            return;
        }

        selectedBorder.gameObject.SetActive(true);

        selectedBorder.position = weaponSlots[selectedWeapon].rectTransform.position;

        weaponNameText.text = weaponNames[selectedWeapon];
    }

    public void UpdateWeapon(int newWeapon)
    {
        selectedWeapon = newWeapon;
    }
}