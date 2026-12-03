using System;
using UnityEngine;

// Goes on the player prefab, next to PlayerWeaponHandler. Holds the current defensive weapon and its uses.
// It's a separate slot: a player can carry a power weapon AND a defensive weapon.
// PlayerController.Shoot calls TryUse while the player has a defensive weapon (it takes priority over the power weapon).
public class PlayerDefensiveHandler : MonoBehaviour
{
    [Tooltip("Where the held weapon model is attached. Uses the FirePoint if left empty.")]
    [SerializeField] private Transform weaponSocket;
    [Tooltip("If true, walking over a different defensive pickup while already holding one swaps to the new one. If false, other defensive pickups are ignored until yours is used up.")]
    [SerializeField] private bool allowSwapping = false;

    public enum UseResult
    {
        None,       // no defensive weapon
        Used,       // used it (e.g. threw the sticky hand)
        Pulled,     // second press on a sticky hand that grabbed someone
        Busy,       // something is still out (e.g. hand flying or snapping back)
        Cooldown    // pressed too soon after the last use
    }

    public DefensiveWeaponData Current { get; private set; }
    public int Uses { get; private set; }
    public bool HasDefensiveWeapon => Current != null;
    // Something this weapon made is still out in the world and waiting for the next shoot press (e.g. the sticky hand)
    public bool IsBusy => activeHand != null;

    // (weapon or null, uses left) - hook a HUD icon/counter up to this
    public event Action<DefensiveWeaponData, int> UsesChanged;

    private GameObject heldModel;
    private float nextUseTime;
    private float equipTime;
    private string unequipReason = "";

    private StickyHand activeHand;

    public bool CanPickUp(DefensiveWeaponData weapon)
    {
        if (weapon == null) return false;
        if (IsBusy) return false;                                   // finish what's out first
        if (!HasDefensiveWeapon) return true;
        if (Current == weapon) return Uses < weapon.uses;           // same weapon: refill
        return allowSwapping;
    }

    public void Equip(DefensiveWeaponData weapon, Transform fallbackSocket)
    {
        if (weapon == null) return;

        unequipReason = "swapped";
        Unequip();
        Current = weapon;
        Uses = weapon.uses;
        equipTime = Time.time;
        nextUseTime = 0f;

        Transform socket = weaponSocket != null ? weaponSocket : fallbackSocket;
        if (weapon.heldModelPrefab != null && socket != null)
        {
            heldModel = Instantiate(weapon.heldModelPrefab, socket);
            heldModel.transform.localPosition = weapon.heldModelOffset;
        }

        UsesChanged?.Invoke(Current, Uses);
        PlaytestLogger.WeaponPickedUp(gameObject, Current.displayName, Current.displayName, Uses);
    }

    // Shoot was pressed while this handler has a weapon or something out.
    public UseResult TryUse(Transform firePoint, GameObject owner)
    {
        // Second press while the hand is out = pull
        if (activeHand != null) return activeHand.PressShoot() ? UseResult.Pulled : UseResult.Busy;

        if (!HasDefensiveWeapon) return UseResult.None;
        if (Time.time < nextUseTime) return UseResult.Cooldown;
        nextUseTime = Time.time + Current.useCooldown;

        switch (Current.kind)
        {
            case DefensiveKind.StickyHand:
                activeHand = StickyHand.Throw(Current.stickyHand, firePoint, owner, OnHandFinished);
                break;
        }

        Uses--;
        UsesChanged?.Invoke(Current, Uses);
        if (Uses <= 0) { unequipReason = "used_up"; Unequip(); }
        return UseResult.Used;
    }

    private void OnHandFinished(StickyHand hand)
    {
        if (activeHand == hand) activeHand = null;
    }

    public void Unequip()
    {
        if (heldModel != null) Destroy(heldModel);
        heldModel = null;
        bool hadWeapon = Current != null;
        if (hadWeapon)
            PlaytestLogger.WeaponLost(gameObject, Current.displayName, Uses, string.IsNullOrEmpty(unequipReason) ? "other" : unequipReason);
        unequipReason = "";
        Current = null;
        Uses = 0;
        if (hadWeapon) UsesChanged?.Invoke(null, 0);
    }

    void Update()
    {
        if (HasDefensiveWeapon && Current.maxHoldTime > 0f && Time.time - equipTime >= Current.maxHoldTime)
        {
            unequipReason = "time_up";
            Unequip();
        }
    }

    void OnDisable() // e.g. player dies/despawns
    {
        if (activeHand != null) activeHand.Cancel();
        activeHand = null;
        unequipReason = "died_or_despawned";
        Unequip();
    }
}
