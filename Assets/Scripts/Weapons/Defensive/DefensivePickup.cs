using System;
using System.Collections;
using UnityEngine;

// Put on a pickup object with a trigger collider (Is Trigger ticked).
// Players walk into it to get the defensive weapon. Works like WeaponPickup, but for the defensive slot.
[RequireComponent(typeof(Collider))]
public class DefensivePickup : MonoBehaviour
{
    [SerializeField] private DefensiveWeaponData weapon;
    [Tooltip("Seconds until it reappears after being picked up. 0 = one-time pickup.")]
    [SerializeField] private float respawnDelay = 20f;

    [Header("Idle animation")]
    [SerializeField] private float spinSpeed = 90f;
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 2f;

    // Raised when a player picks this up (used by DefensiveSpawnPoint)
    public event Action<DefensivePickup> PickedUp;

    public DefensiveWeaponData Weapon => weapon;

    // Disappear for good once picked up (the spawn point decides what comes next)
    public void MakeOneTime() => respawnDelay = 0f;

    // Lets moving levels (e.g. the spinning space station) carry this pickup with the floor.
    public void CarryAround(Vector3 pivot, Quaternion delta)
    {
        startPos = pivot + delta * (startPos - pivot);
    }

    // Lets moving platforms (e.g. the Water Village boat) carry this pickup: follows the platform's move and turn.
    public void CarryWith(Vector3 oldPivot, Vector3 newPivot, Quaternion delta)
    {
        startPos = newPivot + delta * (startPos - oldPivot);
    }

    private Collider col;
    private Renderer[] renderers;
    private Vector3 startPos;
    private bool taken;

    void Awake()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;
        renderers = GetComponentsInChildren<Renderer>();
        startPos = transform.position;
    }

    void Start() => PlaytestLogger.WeaponSpawned(this, weapon != null ? weapon.displayName : name);

    void OnDestroy()
    {
        // Removed without anyone grabbing it. Ignore scene unloads.
        if (!taken && gameObject.scene.isLoaded)
            PlaytestLogger.WeaponDespawned(this, weapon != null ? weapon.displayName : name);
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        var handler = other.GetComponentInParent<PlayerDefensiveHandler>();
        if (handler == null || !handler.CanPickUp(weapon)) return;

        var controller = other.GetComponentInParent<PlayerController>();
        handler.Equip(weapon, controller != null ? controller.FirePoint : null);
        PickedUp?.Invoke(this);

        if (respawnDelay > 0f) StartCoroutine(Respawn());
        else { taken = true; Destroy(gameObject); }
    }

    IEnumerator Respawn()
    {
        SetVisible(false);
        yield return new WaitForSeconds(respawnDelay);
        SetVisible(true);
        PlaytestLogger.WeaponSpawned(this, weapon != null ? weapon.displayName : name);
    }

    void SetVisible(bool visible)
    {
        col.enabled = visible;
        foreach (var r in renderers) r.enabled = visible;
    }
}
