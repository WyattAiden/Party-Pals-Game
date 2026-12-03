using System.Collections;
using UnityEngine;

// Spawns a random defensive weapon pickup here. When someone grabs it, a new random one appears after a delay.
// Works like WeaponSpawnPoint, but draws from a DefensiveSpawnPool.
public class DefensiveSpawnPoint : MonoBehaviour
{
    [SerializeField] private DefensiveSpawnPool pool;
    [Tooltip("Random delay before the first defensive weapon appears at the start of a round (min, max seconds).")]
    [SerializeField] private Vector2 firstSpawnDelay = new Vector2(5f, 10f);
    [Tooltip("Random delay before a new one appears after one is picked up (min, max seconds).")]
    [SerializeField] private Vector2 respawnDelay = new Vector2(12f, 20f);
    [Tooltip("Try not to spawn the same weapon twice in a row here.")]
    [SerializeField] private bool avoidRepeats = true;
    [Tooltip("How high above this point the pickup floats.")]
    [SerializeField] private float pickupHeight = 1f;

    private DefensivePickup current;
    private DefensivePickup lastPrefab;

    void Start()
    {
        StartCoroutine(SpawnAfter(Random.Range(firstSpawnDelay.x, firstSpawnDelay.y)));
    }

    private IEnumerator SpawnAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        Spawn();
    }

    private void Spawn()
    {
        if (pool == null || current != null) return;
        DefensivePickup prefab = pool.PickRandom(avoidRepeats ? lastPrefab : null);
        if (prefab == null) return;

        lastPrefab = prefab;
        current = Instantiate(prefab, transform.position + Vector3.up * pickupHeight, Quaternion.identity);
        current.MakeOneTime();
        current.PickedUp += OnPickedUp;
    }

    private void OnPickedUp(DefensivePickup pickup)
    {
        pickup.PickedUp -= OnPickedUp;
        current = null;
        StartCoroutine(SpawnAfter(Random.Range(respawnDelay.x, respawnDelay.y)));
    }

    void OnDrawGizmos()
    {
        // Cyan so it's easy to tell apart from the orange power weapon spawn points
        Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.9f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * pickupHeight, 0.45f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * pickupHeight);
    }
}
