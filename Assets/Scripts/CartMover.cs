using System.Collections.Generic;
using UnityEngine;

// Moves a minecart in a straight line for a set distance,
// damages and knocks back any player it runs into,
// then destroys itself so carts don't pile up in the scene.
public class CartMover : MonoBehaviour
{
    [Header("Movement")]
    [Tooltip("How fast the cart rolls, in units per second. The spawner's Cannonball Speed overrides this.")]
    [SerializeField] private float speed = 10f;

    [Tooltip("How far the cart travels before it is destroyed.")]
    [SerializeField] private float travelDistance = 40f;

    [Header("Hitting Players")]
    [Tooltip("Health removed from a player the cart runs into.")]
    [SerializeField] private float damage = 20f;

    [Tooltip("How hard a hit player is shoved.")]
    [SerializeField] private float knockbackForce = 20f;

    [Tooltip("0 = shove straight along the track, 1 = shove mostly sideways off the track.")]
    [Range(0f, 1f)]
    [SerializeField] private float sidewaysPush = 0.6f;

    private Vector3 direction;
    private Vector3 startPosition;
    private bool hasDirection;

    // Optional: when a path is set, the cart follows the rails instead of rolling straight.
    private Vector3[] path;
    private float[] pathDistances;
    private float pathLength;
    private float distanceAlongPath;

    // Bottom-centre of the cart model, relative to the cart's pivot (filled in by SetUpHitbox)
    private Vector3 modelBottomCentre;

    // Each player only gets hit once per cart
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();

    // Called by CannonBallSpawn right after the cart is spawned.
    public void SetDirection(Vector3 newDirection, float newSpeed)
    {
        direction = newDirection.normalized;
        speed = newSpeed;
        hasDirection = true;
    }

    // Called by CannonBallSpawn when its spawn point has a CartTrackPath.
    // The cart rides along the points (tops of the rails) and is destroyed at the end.
    public void SetPath(Vector3[] points, float newSpeed)
    {
        if (points == null || points.Length < 2)
            return;

        path = points;
        speed = newSpeed;
        hasDirection = true;

        pathDistances = new float[points.Length];
        for (int i = 1; i < points.Length; i++)
            pathDistances[i] = pathDistances[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        pathLength = pathDistances[points.Length - 1];

        distanceAlongPath = 0f;
        PlaceOnPath();
    }

    private void MoveAlongPath()
    {
        distanceAlongPath += speed * Time.deltaTime;

        // Destroy the cart once it reaches the end of the track
        if (distanceAlongPath >= pathLength)
        {
            Destroy(gameObject);
            return;
        }

        PlaceOnPath();
    }

    // Puts the cart on the rails at the current distance, facing along the track
    private void PlaceOnPath()
    {
        Vector3 point = PointOnPath(distanceAlongPath);

        // Look a little behind and ahead so the cart turns smoothly through bends
        Vector3 tangent = PointOnPath(distanceAlongPath + 0.75f) - PointOnPath(distanceAlongPath - 0.75f);
        if (tangent.sqrMagnitude > 0.0001f)
        {
            direction = tangent.normalized;
            transform.rotation = Quaternion.LookRotation(direction);
        }

        transform.position = point - transform.rotation * Vector3.Scale(modelBottomCentre, transform.localScale);
    }

    private Vector3 PointOnPath(float distance)
    {
        distance = Mathf.Clamp(distance, 0f, pathLength);

        int i = 1;
        while (i < path.Length - 1 && pathDistances[i] < distance)
            i++;

        float segmentLength = pathDistances[i] - pathDistances[i - 1];
        float t = segmentLength > 0.0001f ? (distance - pathDistances[i - 1]) / segmentLength : 0f;
        return Vector3.Lerp(path[i - 1], path[i], t);
    }

    private void Awake()
    {
        SetUpHitbox();
    }

    private void Start()
    {
        startPosition = transform.position;

        // If nothing told us which way to go, roll the way the cart is facing
        if (!hasDirection)
            direction = transform.forward;
    }

    private void Update()
    {
        if (path != null)
        {
            MoveAlongPath();
            return;
        }

        transform.position += direction * speed * Time.deltaTime;

        // Destroy the cart once it has gone far enough
        if (Vector3.Distance(startPosition, transform.position) >= travelDistance)
            Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only things with Health (the players) get hit
        Health health = other.GetComponentInParent<Health>();
        if (health == null || health.IsDead || alreadyHit.Contains(health))
            return;

        alreadyHit.Add(health);
        health.TakeDamage(damage, gameObject);

        // Push through PlayerController so the player slides but can't be shoved through walls
        PlayerController player = health.GetComponent<PlayerController>();
        if (player != null)
            player.ApplyKnockBack(GetPushDirection(health.transform.position) * knockbackForce);
    }

    // Shove the player forward along the track and out to the side they are on
    private Vector3 GetPushDirection(Vector3 playerPosition)
    {
        Vector3 forward = new Vector3(direction.x, 0f, direction.z).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward);

        Vector3 toPlayer = playerPosition - transform.position;
        if (Vector3.Dot(toPlayer, side) < 0f)
            side = -side;

        return Vector3.Lerp(forward, side, sidewaysPush).normalized;
    }

    // Adds a trigger box around the whole cart model, plus a kinematic
    // Rigidbody so Unity reports when it overlaps a player.
    private void SetUpHitbox()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        // Measure the cart model in the cart's own (local) space
        Bounds localBounds = new Bounds();
        bool first = true;
        foreach (Renderer r in renderers)
        {
            Bounds b = r.bounds;
            Vector3 min = b.min;
            Vector3 max = b.max;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                Vector3 local = transform.InverseTransformPoint(corner);
                if (first) { localBounds = new Bounds(local, Vector3.zero); first = false; }
                else localBounds.Encapsulate(local);
            }
        }

        modelBottomCentre = new Vector3(localBounds.center.x, localBounds.min.y, localBounds.center.z);

        BoxCollider hitbox = gameObject.AddComponent<BoxCollider>();
        hitbox.isTrigger = true;
        hitbox.center = localBounds.center;
        hitbox.size = localBounds.size;

        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    // Shows the cart's path in the Scene view when it is selected
    private void OnDrawGizmosSelected()
    {
        if (path != null)
        {
            Gizmos.color = Color.yellow;
            for (int i = 1; i < path.Length; i++)
                Gizmos.DrawLine(path[i - 1], path[i]);
            return;
        }

        Vector3 from = Application.isPlaying ? startPosition : transform.position;
        Vector3 dir = Application.isPlaying ? direction : transform.forward;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(from, from + dir * travelDistance);
        Gizmos.DrawWireSphere(from + dir * travelDistance, 0.5f);
    }
}
