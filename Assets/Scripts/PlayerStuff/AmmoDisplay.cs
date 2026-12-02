using UnityEngine;
using UnityEngine.UI;

public class AmmoDisplay : MonoBehaviour
{
    [Header("GlueGun")]
    [SerializeField] private GameObject glueAmmoGroup;
    [SerializeField] private RectTransform plunger;
    [SerializeField] private Image glueStick;
    [SerializeField] private float plungerFullX;
    [SerializeField] private float plungerEmptyX;
    [SerializeField] private Image glueIcon;
    [SerializeField] private string glueGunName;

    [Header("BlastBox")]
    [SerializeField] private Image blastBoxIcon;
    [SerializeField] private string blastBoxName;
    [SerializeField] private GameObject blastBoxAmmoDisplay;
    [SerializeField] private Image[] blastBoxAmmo;

    private PlayerWeaponHandler weaponHandler;

    public void Setup(PlayerWeaponHandler w)
    {
        weaponHandler = w;
        w.AmmoChanged += OnAmmoChanged;
        HideWeaponUI();

    }

    private void OnAmmoChanged(PowerWeaponData weapon, int ammo)
    {
        if (weapon == null)
        {
            HideWeaponUI();
            return;
        }
        else if (weapon.displayName == glueGunName)
        {
            HideWeaponUI();
            glueIcon.gameObject.SetActive(true);
            glueAmmoGroup.SetActive(true);

            float t = (float)ammo / weapon.startingAmmo;
            glueStick.fillAmount = t;
            float x = Mathf.Lerp(plungerEmptyX, plungerFullX, t);
            Vector2 pos = plunger.anchoredPosition;
            pos.x = x;
            plunger.anchoredPosition = pos;

        }
        else if (weapon.displayName == blastBoxName)
        {
            HideWeaponUI();
            blastBoxIcon.gameObject.SetActive(true);
            blastBoxAmmoDisplay.SetActive(true);
            for (int i = 0; i < ammo && i < blastBoxAmmo.Length; i++)
            {
                blastBoxAmmo[i].gameObject.SetActive(true);
            }

        }
        else
        {
            HideWeaponUI();
        }
    }

    private void HideWeaponUI()
    {
        glueIcon.gameObject.SetActive(false);
        glueAmmoGroup.SetActive(false);
        blastBoxIcon.gameObject.SetActive(false);
        blastBoxAmmoDisplay.SetActive(false);
        foreach (var icon in blastBoxAmmo)
        {
            icon.gameObject.SetActive(false);
        }

    }

    private void OnDestroy()
    {
        if (weaponHandler != null)
        {
            weaponHandler.AmmoChanged -= OnAmmoChanged;
        }
    }

}
