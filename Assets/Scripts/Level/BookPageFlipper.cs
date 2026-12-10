using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Every interval, the top page of the right-hand stack swings over the spine on a hinge and lands
// on top of the left-hand stack. Pages only ever go right to left; once every page is on the left, flipping stops.
// Pages stay rigid. Their colliders are switched off while they're in the air so they don't hit players.
public class BookPageFlipper : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Seconds between page flips.")]
    [SerializeField] private float interval = 60f;
    [Tooltip("How long one flip takes, in seconds.")]
    [SerializeField] private float flipDuration = 1.6f;

    [Header("Pages")]
    [Tooltip("Pages to flip, top of the right-hand stack first. Filled from RightPages (highest first) if left empty.")]
    [SerializeField] private List<Transform> pages = new List<Transform>();
    [SerializeField] private Transform rightPages;
    [SerializeField] private Transform leftPages;
    [Tooltip("The book cover. Its centre is the spine the pages hinge on. Found automatically if left empty.")]
    [SerializeField] private Transform bookCover;
    [Tooltip("Tiny gap left under a landed page so it doesn't flicker against what it lands on.")]
    [SerializeField] private float landingGap = 0.002f;

    private struct PagePose { public Vector3 pos; public float angle; }

    private PagePose[] rest;
    private int flippedCount;
    private bool flipping;
    private float spineX;

    void Start()
    {
        if (rightPages == null) rightPages = transform.Find("RightPages");
        if (leftPages == null) leftPages = transform.Find("LeftPages");
        if (bookCover == null && transform.parent != null) bookCover = transform.parent.Find("BookCover");

        if (pages.Count == 0 && rightPages != null)
        {
            foreach (Transform child in rightPages)
                if (child.GetComponent<Renderer>() != null) pages.Add(child);
            pages.Sort((a, b) => b.position.y.CompareTo(a.position.y)); // top of the stack first
        }

        spineX = bookCover != null ? bookCover.position.x : transform.position.x;

        rest = new PagePose[pages.Count];
        for (int i = 0; i < pages.Count; i++)
            rest[i] = new PagePose { pos = pages[i].position, angle = Mathf.DeltaAngle(0f, pages[i].eulerAngles.z) };

        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var wait = new WaitForSeconds(interval);
        while (flippedCount < pages.Count)
        {
            yield return wait;
            yield return FlipNext();
        }
    }

    [ContextMenu("Flip Now")]
    public void FlipNow()
    {
        if (!Application.isPlaying || flipping || flippedCount >= pages.Count) return;
        StartCoroutine(FlipNext());
    }

    private IEnumerator FlipNext()
    {
        if (flipping || flippedCount >= pages.Count) yield break;

        int i = flippedCount;
        var from = new PagePose { pos = pages[i].position, angle = rest[i].angle };
        var to = LandingOnLeft(i);
        flippedCount++;
        yield return Swing(i, from, to);
    }

    // Mirror of the page's resting spot across the spine, sitting on top of whatever is already on the left.
    private PagePose LandingOnLeft(int i)
    {
        Transform page = pages[i];
        float x = 2f * spineX - rest[i].pos.x;
        float z = rest[i].pos.z;

        float surface = float.NegativeInfinity;
        foreach (var h in Physics.RaycastAll(new Vector3(x, rest[i].pos.y + 50f, z), Vector3.down, 100f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.transform == page || h.transform.IsChildOf(page)) continue;
            bool partOfBook = h.transform.IsChildOf(transform) || (bookCover != null && h.transform.IsChildOf(bookCover));
            if (partOfBook && h.point.y > surface) surface = h.point.y;
        }
        if (float.IsNegativeInfinity(surface)) surface = rest[i].pos.y - HalfThickness(page);

        return new PagePose
        {
            pos = new Vector3(x, surface + HalfThickness(page) + landingGap, z),
            angle = 180f - rest[i].angle // mirrored tilt, turned over
        };
    }

    private static float HalfThickness(Transform page)
    {
        var mf = page.GetComponent<MeshFilter>();
        float local = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.extents.y : 0.5f;
        return local * page.lossyScale.y;
    }

    // Rotates the page about its spine-side edge while that edge slides from its start spot to its end spot.
    private IEnumerator Swing(int i, PagePose from, PagePose to)
    {
        flipping = true;
        Transform page = pages[i];
        Vector3 euler = page.eulerAngles;

        // the page edge nearest the spine is the hinge
        var mf = page.GetComponent<MeshFilter>();
        Bounds mb = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
        Vector3 edgeA = mb.center + new Vector3(-mb.extents.x, 0f, 0f);
        Vector3 edgeB = mb.center + new Vector3(mb.extents.x, 0f, 0f);
        Vector3 hingeLocal = Mathf.Abs(page.TransformPoint(edgeA).x - spineX) < Mathf.Abs(page.TransformPoint(edgeB).x - spineX) ? edgeA : edgeB;
        Vector3 offset = Vector3.Scale(hingeLocal, page.lossyScale);

        Vector3 hinge0 = from.pos + Quaternion.Euler(euler.x, euler.y, from.angle) * offset;
        Vector3 hinge1 = to.pos + Quaternion.Euler(euler.x, euler.y, to.angle) * offset;

        var colliders = page.GetComponentsInChildren<Collider>();
        foreach (var c in colliders) c.enabled = false;

        float t = 0f;
        while (t < flipDuration)
        {
            t += Time.deltaTime;
            Place(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / flipDuration)));
            yield return null;
        }
        Place(1f);

        foreach (var c in colliders) c.enabled = true;
        flipping = false;

        void Place(float s)
        {
            float a = Mathf.Lerp(from.angle, to.angle, s);
            Quaternion r = Quaternion.Euler(euler.x, euler.y, a);
            page.SetPositionAndRotation(Vector3.Lerp(hinge0, hinge1, s) - r * offset, r);
        }
    }
}
