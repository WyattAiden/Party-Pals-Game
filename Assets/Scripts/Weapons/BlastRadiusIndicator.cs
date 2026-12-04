using UnityEngine;

// Put on an explosive projectile (next to AreaBlastOnHit) to show its blast radius on the ground.
// While it flies, a ring the size of the blast follows underneath it, so players can see where it's safe to stand.
// When it explodes, AreaBlastOnHit calls Flash() to show the real blast area for a moment.
// Everything is drawn in code (no textures needed).
public class BlastRadiusIndicator : MonoBehaviour
{
    [Tooltip("0 = use the radius from AreaBlastOnHit on this object.")]
    [SerializeField] private float radiusOverride = 0f;
    [SerializeField] private Color color = new Color(1f, 0.35f, 0.1f, 0.9f);
    [Tooltip("Opacity of the filled disc inside the ring.")]
    [Range(0f, 1f)] [SerializeField] private float fillAlpha = 0.15f;
    [SerializeField] private float ringWidth = 0.12f;
    [Tooltip("How far below the rocket to look for ground.")]
    [SerializeField] private float maxGroundDistance = 30f;
    [Tooltip("Pulses per second, so the ring reads as a warning.")]
    [SerializeField] private float pulseSpeed = 3f;

    private const int Segments = 48;
    private static Material sharedMaterial;

    private GameObject ring;
    private LineRenderer line;
    private MeshRenderer fill;
    private float radius;

    void Start()
    {
        var blast = GetComponent<AreaBlastOnHit>();
        var mine = GetComponent<JackInTheBoxMine>();
        radius = radiusOverride > 0f ? radiusOverride : (blast != null ? blast.Radius : (mine != null ? mine.ExplosionRadius : 3f));
        ring = BuildRing(radius, ringWidth, color, fillAlpha, out line, out fill);
        ring.SetActive(false);
    }

    void LateUpdate()
    {
        if (ring == null) return;
        if (!FindGround(transform.position + Vector3.up * 1f, out var hit))
        {
            ring.SetActive(false);
            return;
        }
        ring.SetActive(true);
        ring.transform.SetPositionAndRotation(hit.point + hit.normal * 0.03f, Quaternion.FromToRotation(Vector3.up, hit.normal));

        // Pulse, and get stronger as the rocket gets closer to the ground
        float height = Mathf.Clamp01(hit.distance - 1f / 8f);
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f);
        SetAlpha(line, fill, color.a * pulse * Mathf.Lerp(1f, 0.5f, height), fillAlpha * Mathf.Lerp(1f, 0.4f, height));
    }

    void OnDestroy()
    {
        if (ring != null) Destroy(ring);
    }

    private bool FindGround(Vector3 from, out RaycastHit best)
    {
        best = default;
        float bestDist = float.MaxValue;
        foreach (var hit in Physics.RaycastAll(from, Vector3.down, maxGroundDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<Health>() != null) continue;     // players
            if (hit.collider.GetComponentInParent<Projectile>() != null) continue; // itself / other shots
            if (hit.distance < bestDist) { bestDist = hit.distance; best = hit; }
        }
        return bestDist < float.MaxValue;
    }

    // Brief flash showing the area an explosion actually covered.
    public static void Flash(Vector3 center, float radius, Color color, float duration = 0.5f)
    {
        var go = BuildRing(radius, 0.15f, color, 0.35f, out _, out _);
        Vector3 pos = center;
        if (Physics.Raycast(center + Vector3.up * 0.5f, Vector3.down, out var hit, radius + 1f, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<Health>() == null)
            pos = hit.point + hit.normal * 0.03f;
        go.transform.position = pos;
        go.AddComponent<BlastFlashFade>().Init(duration, color.a, 0.35f);
    }

    private static GameObject BuildRing(float radius, float width, Color color, float fillAlpha, out LineRenderer line, out MeshRenderer fill)
    {
        if (sharedMaterial == null) sharedMaterial = new Material(Shader.Find("Sprites/Default"));

        var root = new GameObject("BlastRadiusIndicator");

        // Lay the line flat on the ground (TransformZ alignment faces the line along the object's Z)
        var lineHolder = new GameObject("Ring");
        lineHolder.transform.SetParent(root.transform, false);
        lineHolder.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        line = lineHolder.AddComponent<LineRenderer>();
        line.sharedMaterial = sharedMaterial;
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Segments;
        line.widthMultiplier = width;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.alignment = LineAlignment.TransformZ;
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
        }

        // Filled disc
        var disc = new GameObject("Fill");
        disc.transform.SetParent(root.transform, false);
        disc.AddComponent<MeshFilter>().sharedMesh = DiscMesh(radius);
        fill = disc.AddComponent<MeshRenderer>();
        fill.sharedMaterial = sharedMaterial;
        fill.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fill.receiveShadows = false;

        SetColor(line, fill, color, fillAlpha);
        return root;
    }

    private static Mesh DiscMesh(float radius)
    {
        var verts = new Vector3[Segments + 1];
        var tris = new int[Segments * 3];
        verts[0] = Vector3.zero;
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            verts[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            tris[i * 3] = 0;
            tris[i * 3 + 1] = (i + 1) % Segments + 1;
            tris[i * 3 + 2] = i + 1;
        }
        var mesh = new Mesh { name = "BlastDisc", vertices = verts, triangles = tris };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void SetColor(LineRenderer line, MeshRenderer fill, Color c, float fillAlpha)
    {
        line.startColor = line.endColor = c;
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_Color", new Color(c.r, c.g, c.b, fillAlpha));
        fill.SetPropertyBlock(mpb);
    }

    internal static void SetAlpha(LineRenderer line, MeshRenderer fill, float ringAlpha, float fillAlpha)
    {
        var c = line.startColor; c.a = ringAlpha;
        line.startColor = line.endColor = c;
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_Color", new Color(c.r, c.g, c.b, fillAlpha));
        fill.SetPropertyBlock(mpb);
    }
}

// Fades out and removes an explosion flash ring.
public class BlastFlashFade : MonoBehaviour
{
    private float duration, ringAlpha, fillAlpha, start;
    private LineRenderer line;
    private MeshRenderer fill;

    public void Init(float duration, float ringAlpha, float fillAlpha)
    {
        this.duration = duration; this.ringAlpha = ringAlpha; this.fillAlpha = fillAlpha;
        start = Time.time;
        line = GetComponentInChildren<LineRenderer>();
        fill = GetComponentInChildren<MeshRenderer>();
    }

    void Update()
    {
        float t = (Time.time - start) / duration;
        if (t >= 1f) { Destroy(gameObject); return; }
        BlastRadiusIndicator.SetAlpha(line, fill, ringAlpha * (1f - t), fillAlpha * (1f - t));
    }
}
