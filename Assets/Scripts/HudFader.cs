using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Fades a player HUD panel (anything with a HealthPanel) when any player is on screen behind it,
/// so the HUD never hides a player. Auto-attaches to Camera.main in every scene; no setup needed.
/// Uses a CanvasGroup added at runtime, so the scenes/prefabs themselves are not changed.
/// </summary>
[DisallowMultipleComponent]
public class HudFader : MonoBehaviour
{
    [Tooltip("Panel opacity while a player is behind it.")]
    [Range(0f, 1f)] public float fadedAlpha = 0.3f;
    [Tooltip("Opacity change per second.")]
    public float fadeSpeed = 6f;
    [Tooltip("Extra screen space (pixels at 1080p) around each player that also counts as overlapping.")]
    public float padding = 30f;

    class PanelEntry
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Canvas canvas;
        public bool addedGroup;
    }

    readonly List<PanelEntry> panels = new List<PanelEntry>();
    readonly List<Rect> playerRects = new List<Rect>();
    readonly Vector3[] corners = new Vector3[4];
    Camera cam;
    float rescanTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToMainCamera();
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m) => AttachToMainCamera();

    static void AttachToMainCamera()
    {
        var c = Camera.main;
        if (c != null && c.GetComponent<HudFader>() == null) c.gameObject.AddComponent<HudFader>();
    }

    void Awake() => cam = GetComponent<Camera>();

    void OnEnable() => Rescan();

    void Rescan()
    {
        foreach (var hp in FindObjectsByType<HealthPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var rt = hp.transform as RectTransform;
            if (rt == null || panels.Exists(p => p.rect == rt)) continue;
            var group = hp.GetComponent<CanvasGroup>();
            bool added = false;
            if (group == null) { group = hp.gameObject.AddComponent<CanvasGroup>(); added = true; }
            panels.Add(new PanelEntry { rect = rt, group = group, canvas = hp.GetComponentInParent<Canvas>(), addedGroup = added });
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;

        // Pick up HUD panels spawned after the scene loaded.
        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f) { rescanTimer = 1f; Rescan(); }

        // Screen-space boxes around every player.
        playerRects.Clear();
        float pad = padding * Screen.height / 1080f;
        foreach (var pi in PlayerInput.all)
        {
            if (pi == null || !pi.isActiveAndEnabled) continue;
            Rect r;
            if (TryGetScreenRect(pi, pad, out r)) playerRects.Add(r);
        }

        float step = fadeSpeed * Time.unscaledDeltaTime;
        for (int i = panels.Count - 1; i >= 0; i--)
        {
            var p = panels[i];
            if (p.rect == null || p.group == null) { panels.RemoveAt(i); continue; }
            if (!p.rect.gameObject.activeInHierarchy) continue;

            Rect panelRect = GetPanelScreenRect(p);
            bool covered = false;
            foreach (var r in playerRects) if (panelRect.Overlaps(r)) { covered = true; break; }

            p.group.alpha = Mathf.MoveTowards(p.group.alpha, covered ? fadedAlpha : 1f, step);
        }
    }

    Rect GetPanelScreenRect(PanelEntry p)
    {
        p.rect.GetWorldCorners(corners);
        Camera uiCam = (p.canvas != null && p.canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? p.canvas.worldCamera : null;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 4; i++)
        {
            Vector2 s = RectTransformUtility.WorldToScreenPoint(uiCam, corners[i]);
            min = Vector2.Min(min, s);
            max = Vector2.Max(max, s);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    bool TryGetScreenRect(PlayerInput pi, float pad, out Rect rect)
    {
        rect = default;
        Bounds b;
        var cc = pi.GetComponentInChildren<CharacterController>();
        if (cc != null) b = cc.bounds;
        else
        {
            var col = pi.GetComponentInChildren<Collider>();
            if (col == null) return false;
            b = col.bounds;
        }

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        bool any = false;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 s = cam.WorldToScreenPoint(c);
            if (s.z <= 0f) continue;
            any = true;
            min = Vector2.Min(min, s);
            max = Vector2.Max(max, s);
        }
        if (!any) return false;
        rect = Rect.MinMaxRect(min.x - pad, min.y - pad, max.x + pad, max.y + pad);
        return true;
    }

    void OnDisable()
    {
        foreach (var p in panels)
        {
            if (p.group == null) continue;
            if (p.addedGroup) Destroy(p.group);
            else p.group.alpha = 1f;
        }
        panels.Clear();
    }
}
