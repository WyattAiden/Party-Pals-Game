using UnityEngine;

// What a defensive weapon does when you press shoot. Add new kinds here as new defensive weapons get made.
public enum DefensiveKind
{
    [Tooltip("Throws a sticky hand that grabs a player; shoot again to yank them in.")]
    StickyHand
}

// One asset per defensive weapon: right-click in the Project window > Create > Party Pals > Defensive Weapon
// Defensive weapons live in their own slot on the player (PlayerDefensiveHandler), separate from power weapons.
// While you hold one it takes over the shoot button until its uses run out.
[CreateAssetMenu(menuName = "Party Pals/Defensive Weapon", fileName = "NewDefensiveWeapon")]
public class DefensiveWeaponData : ScriptableObject
{
    public string displayName = "Defensive Weapon";

    [Header("Type")]
    [Tooltip("What pressing shoot does with this weapon.")]
    public DefensiveKind kind = DefensiveKind.StickyHand;

    [Header("Visuals")]
    [Tooltip("Optional model shown on the player while they hold this weapon.")]
    public GameObject heldModelPrefab;
    [Tooltip("Where the held model sits relative to the player's fire point.")]
    public Vector3 heldModelOffset = Vector3.zero;
    [Tooltip("Icon shown on the player's HUD panel while they hold this (see DefensiveDisplay).")]
    public Sprite hudIcon;

    [Header("Uses")]
    [Tooltip("How many times it can be used before it's gone. 1 = one use.")]
    [Min(1)] public int uses = 1;
    [Tooltip("Seconds between uses (only matters if Uses is more than 1).")]
    [Min(0f)] public float useCooldown = 0.3f;

    [Header("Limits")]
    [Tooltip("Seconds before the weapon is taken away even if it hasn't been used. 0 = no time limit.")]
    [Min(0f)] public float maxHoldTime = 0f;

    [Header("Sticky Hand (only used when Type = Sticky Hand)")]
    [Tooltip("Shoot throws the hand. If it grabs a player they can't move or shoot and are tied to you. Shoot again to yank them in.")]
    public StickyHandSettings stickyHand = new StickyHandSettings();
}
