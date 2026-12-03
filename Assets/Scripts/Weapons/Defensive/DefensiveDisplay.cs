using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Goes on a player's HUD panel, next to AmmoDisplay. Shows the defensive weapon they're holding.
// PlayerHUD calls Setup when the player joins. Every field is optional - hook up whichever UI bits the panel has.
public class DefensiveDisplay : MonoBehaviour
{
    [Tooltip("Turned on while the player holds a defensive weapon, off otherwise.")]
    [SerializeField] private GameObject group;
    [Tooltip("Shows the weapon's HUD Icon (set on each Defensive Weapon asset).")]
    [SerializeField] private Image icon;
    [Tooltip("Shows the weapon's name, plus uses left if it has more than one.")]
    [SerializeField] private TMP_Text label;

    private PlayerDefensiveHandler handler;

    public void Setup(PlayerDefensiveHandler h)
    {
        if (handler != null) handler.UsesChanged -= OnUsesChanged;
        handler = h;
        if (handler != null) handler.UsesChanged += OnUsesChanged;
        OnUsesChanged(handler != null ? handler.Current : null, handler != null ? handler.Uses : 0);
    }

    private void OnUsesChanged(DefensiveWeaponData weapon, int uses)
    {
        bool show = weapon != null && uses > 0;
        if (group != null) group.SetActive(show);

        if (icon != null)
        {
            icon.gameObject.SetActive(show && weapon.hudIcon != null);
            if (show) icon.sprite = weapon.hudIcon;
        }

        if (label != null)
        {
            label.gameObject.SetActive(show);
            if (show) label.text = weapon.uses > 1 ? $"{weapon.displayName} x{uses}" : weapon.displayName;
        }
    }

    private void OnDestroy()
    {
        if (handler != null) handler.UsesChanged -= OnUsesChanged;
    }
}
