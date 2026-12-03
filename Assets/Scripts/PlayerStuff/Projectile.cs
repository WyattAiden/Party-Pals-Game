using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    // Note: shots ignore each other's colliders. To let a shot be shot down (e.g. the rocket), tick Can Be Shot Down below.
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float knockbackForce = 30f;

    [Header("Arc (leave at 0 for a straight shot)")]
    [SerializeField] private float gravity = 0f;
    [SerializeField] private float launchUpSpeed = 0f;
    private float verticalSpeed;

    [Header("Piercing (e.g. a slash that cuts across the screen)")]
    [Tooltip("Keep going after hitting a player, hitting each player only once.")]
    [SerializeField] private bool piercePlayers = false;
    [Tooltip("Ignore walls, floors and other scenery (anything without Health).")]
    [SerializeField] private bool passThroughScenery = false;
    private readonly HashSet<Health> alreadyHit = new HashSet<Health>();
    private Collider ownCollider;
    private bool spent; // already hit something and is being destroyed

    [Header("Shoot down (e.g. rockets)")]
    [Tooltip("Any shot (or beam) that touches this in mid-air sets it off: its hit effects (e.g. the rocket's explosion) go off where it is, credited to whoever shot it.")]
    [SerializeField] private bool canBeShotDown = false;
    [Tooltip("Size of the area other shots have to hit to shoot this down. Bigger = easier to hit. Only used if Can Be Shot Down is on.")]
    [SerializeField, Min(0.05f)] private float shootDownRadius = 0.75f;

    // Every shot-down-able projectile currently flying
    private static readonly List<Projectile> shootable = new List<Projectile>();
    private float spawnTime;
    private float hitRadius; // this shot's own size, for hitting shootable projectiles

    [HideInInspector] public GameObject owner;

    // Where the projectile was last frame (used to find the exact surface it hit)
    public Vector3 LastPosition { get; private set; }

    void Start()
    {
        Destroy(gameObject, lifetime);
        verticalSpeed = launchUpSpeed;
        LastPosition = transform.position;
    }

    void Awake()
    {
        foreach (var c in GetComponents<Collider>())
            if (c.enabled) { ownCollider = c; break; }
        spawnTime = Time.time;
    }

    void OnEnable() { if (canBeShotDown && !shootable.Contains(this)) shootable.Add(this); }
    void OnDisable() => shootable.Remove(this);

    void Update()
    {
        Vector3 start = transform.position;
        LastPosition = start;
        transform.Translate(Vector3.forward * speed * Time.deltaTime);

        if (gravity != 0f || verticalSpeed != 0f)
        {
            verticalSpeed -= gravity * Time.deltaTime;
            transform.position += Vector3.up * verticalSpeed * Time.deltaTime;
        }

        SweepForHits(start, transform.position);
    }

    // Fast shots (or low frame rates) can jump past a player in a single frame.
    // Check the whole path travelled this frame so nothing gets tunnelled through.
    private void SweepForHits(Vector3 start, Vector3 end)
    {
        if (spent || ownCollider == null) return;
        Vector3 delta = end - start;
        float dist = delta.magnitude;
        if (dist < 0.0001f) return;
        Vector3 dir = delta / dist;
        Vector3 scale = transform.lossyScale;

        // Did this shot fly through a rocket (or anything else that can be shot down)?
        if (hitRadius <= 0f)
            hitRadius = ownCollider is SphereCollider s
                ? s.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))
                : ownCollider.bounds.extents.magnitude * 0.5f;
        if (ShootDownAlong(start, end, hitRadius, owner, this) > 0)
        {
            if (canBeShotDown) { ShootDown(owner); return; } // e.g. rocket vs rocket: both go off
            if (!piercePlayers) { spent = true; Destroy(gameObject); return; } // the shot is used up
        }

        RaycastHit[] hits;
        if (ownCollider is BoxCollider box)
        {
            Vector3 half = Vector3.Scale(box.size * 0.5f, scale);
            Vector3 center = start + transform.rotation * Vector3.Scale(box.center, scale);
            hits = Physics.BoxCastAll(center, half, dir, transform.rotation, dist, ~0, QueryTriggerInteraction.Ignore);
        }
        else if (ownCollider is SphereCollider sphere)
        {
            float r = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            Vector3 center = start + transform.rotation * Vector3.Scale(sphere.center, scale);
            hits = Physics.SphereCastAll(center, r, dir, dist, ~0, QueryTriggerInteraction.Ignore);
        }
        else
        {
            hits = Physics.SphereCastAll(start, ownCollider.bounds.extents.magnitude * 0.5f, dir, dist, ~0, QueryTriggerInteraction.Ignore);
        }

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider == ownCollider) continue;
            OnTriggerEnter(hit.collider);
            if (spent) break;
        }
    }

    // Sets this projectile off in mid-air (it was shot). Its hit effects go off right here, credited to the shooter.
    public void ShootDown(GameObject shooter)
    {
        if (spent) return;
        spent = true;
        shootable.Remove(this);
        GameObject credit = shooter != null ? shooter : owner;
        foreach (var effect in GetComponents<IProjectileHitEffect>())
            effect.OnProjectileHit(ownCollider, credit, LastPosition);
        Destroy(gameObject);
    }

    // Shoots down every shootable projectile whose hit area touches the line from 'from' to 'to'
    // (thickened by 'radius'). Used by projectiles and by things like beams. Returns how many went off.
    public static int ShootDownAlong(Vector3 from, Vector3 to, float radius, GameObject shooter, Projectile ignore = null)
    {
        if (shootable.Count == 0) return 0;
        int count = 0;
        foreach (var target in shootable.ToArray())
        {
            if (target == null || target == ignore || target.spent) continue;
            // Shots from the same volley (e.g. spread pellets fired together) don't hit each other
            if (ignore != null && target.owner == ignore.owner && Mathf.Abs(target.spawnTime - ignore.spawnTime) < 0.05f) continue;
            Vector3 c = target.transform.position;
            Vector3 seg = to - from;
            float len2 = seg.sqrMagnitude;
            float k = len2 > 0.000001f ? Mathf.Clamp01(Vector3.Dot(c - from, seg) / len2) : 0f;
            float reach = radius + target.shootDownRadius;
            if ((from + seg * k - c).sqrMagnitude <= reach * reach)
            {
                target.ShootDown(shooter);
                count++;
            }
        }
        return count;
    }

    void OnTriggerEnter(Collider other)
    {
        if (spent) return;
        if (other.gameObject == owner) return;
        if (other.GetComponent<WeaponPickup>() != null) return; // fly through pickups
        if (other.GetComponent<DefensivePickup>() != null) return;
        if (other.GetComponent<Projectile>() != null) return;   // shots don't destroy each other (spread weapons)
        if (other.GetComponent<GluePuddle>() != null) return;   // fly over glue puddles

        Health target = other.GetComponentInParent<Health>();
        if (passThroughScenery && target == null) return;
        if (piercePlayers && target != null && !alreadyHit.Add(target)) return; // already cut this player

        if (other.TryGetComponent(out Health health))
            health.TakeDamage(damage, owner);
        else if (target != null && target.GetComponent<PlayerController>() == null)
            target.TakeDamage(damage, owner); // e.g. a turret: its Health is on the parent of the part that got hit

        // Push players through PlayerController so they slide but can't be shoved through walls
        PlayerController hitPlayer = other.GetComponentInParent<PlayerController>();
        if (hitPlayer != null && hitPlayer.gameObject != owner)
        {
            Vector3 push = transform.forward;
            push.y = 0f;
            if (push.sqrMagnitude > 0.0001f) hitPlayer.ApplyKnockBack(push.normalized * knockbackForce);
        }

        // Special effects on this projectile (glue, etc.) - see IProjectileHitEffect
        foreach (var effect in GetComponents<IProjectileHitEffect>())
            effect.OnProjectileHit(other, owner, LastPosition);

        if (piercePlayers && target != null) return; // keep flying
        spent = true;
        Destroy(gameObject);
    }
}