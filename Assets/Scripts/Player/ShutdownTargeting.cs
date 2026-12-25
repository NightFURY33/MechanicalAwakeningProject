using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class ShutdownTargeting : MonoBehaviour
{
    [SerializeField, Min(1)] int capacity = 3;
    [SerializeField, Min(0.5f)] float range = 8f;
    [SerializeField, Min(0.25f)] float radius = 2.2f;
    [SerializeField, Min(1f)] float signalSpeed = 10f;
    // Optional per-scene exception. All regular robots still shut down immediately.
    [SerializeField] Health armoredTarget;
    [SerializeField, Min(1)] int armorDamage = 3;
    public bool SuppressShooting => aiming || blockUntilRelease;

    int charges;
    bool aiming, blockUntilRelease;
    Vector3 target;
    GameObject aimRing, pulseRing, echoRing, pulseFlash;
    LineRenderer pulseLine, echoLine;
    SpriteRenderer flashRenderer;
    Material lineMaterial;
    float pulseElapsed;
    const float PulseDuration = 0.4f;
    readonly List<Signal> signals = new List<Signal>();
    Texture2D signalTexture;
    Sprite signalSprite;

    sealed class Signal
    {
        public GameObject visual;
        public LineRenderer trail;
        public Vector3 start, end;
        public float elapsed, duration;
    }

    public bool AddCharges(int amount)
    {
        if (amount <= 0 || charges >= capacity) return false;
        charges = Mathf.Min(capacity, charges + amount);
        return true;
    }

    void Update()
    {
        if (!Input.GetMouseButton(0)) blockUntilRelease = false;
        UpdateSignals();
        UpdatePulse();
        if (Time.timeScale == 0f)
        {
            StopAiming();
            return;
        }
        if (Input.GetKeyDown(KeyCode.J))
        {
            if (aiming) StopAiming();
            else if (charges > 0) aiming = true;
        }
        if (!aiming) return;
        if (Input.GetMouseButtonDown(1))
        {
            StopAiming();
            return;
        }
        Camera cam = Camera.main;
        if (!cam) { StopAiming(); return; }
        target = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 offset = Vector2.ClampMagnitude((Vector2)(target - transform.position), range);
        target = transform.position + new Vector3(offset.x, offset.y, 0f);
        target.z = 0f;
        if (!aimRing) aimRing = MakeRing("Shutdown target", out _);
        aimRing.transform.position = target;
        DrawCircle(aimRing.GetComponent<LineRenderer>(), radius);
        if (Input.GetMouseButtonDown(0))
        {
            blockUntilRelease = true;
            charges--;
            LaunchSignal(target);
            StopAiming();
        }
    }

    void LaunchSignal(Vector3 destination)
    {
        EnsureSignalSprite();
        if (!lineMaterial) lineMaterial = new Material(Shader.Find("Sprites/Default"));
        Vector3 start = transform.position;
        start.z = destination.z;
        var visual = new GameObject("Shutdown signal");
        visual.transform.position = start;
        var sprite = visual.AddComponent<SpriteRenderer>();
        sprite.sprite = signalSprite;
        sprite.sortingLayerName = "Effects";
        sprite.sortingOrder = 27;
        visual.transform.localScale = Vector3.one * 0.55f;
        var trailObject = new GameObject("Signal trail");
        var trail = trailObject.AddComponent<LineRenderer>();
        trail.sharedMaterial = lineMaterial;
        trail.useWorldSpace = true;
        trail.positionCount = 2;
        trail.widthMultiplier = 0.12f;
        trail.startColor = new Color(0.2f, 1f, 0.85f, 0f);
        trail.endColor = new Color(0.7f, 1f, 0.95f, 0.9f);
        trail.sortingLayerName = "Effects";
        trail.sortingOrder = 26;
        trail.SetPosition(0, start);
        trail.SetPosition(1, start);
        signals.Add(new Signal
        {
            visual = visual, trail = trail, start = start, end = destination,
            duration = Mathf.Max(0.12f, Vector3.Distance(start, destination) / signalSpeed)
        });
    }

    void UpdateSignals()
    {
        for (int i = signals.Count - 1; i >= 0; i--)
        {
            Signal signal = signals[i];
            signal.elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(signal.elapsed / signal.duration);
            Vector3 position = Vector3.Lerp(signal.start, signal.end, t);
            signal.visual.transform.position = position;
            Vector3 direction = (signal.end - signal.start).normalized;
            float tailLength = Mathf.Min(0.8f, Vector3.Distance(signal.start, position));
            signal.trail.SetPosition(0, position - direction * tailLength);
            signal.trail.SetPosition(1, position);
            if (t < 1f) continue;
            Destroy(signal.visual);
            Destroy(signal.trail.gameObject);
            signals.RemoveAt(i);
            ApplyPulse(signal.end);
        }
    }

    void EnsureSignalSprite()
    {
        if (signalSprite) return;
        const int size = 32;
        signalTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        signalTexture.name = "Shutdown signal glow";
        signalTexture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * (size * 0.5f)) / (size * 0.5f);
            float alpha = Mathf.Clamp01(1f - distance);
            signalTexture.SetPixel(x, y, new Color(Mathf.Lerp(0.2f, 1f, alpha), 1f, 0.9f, alpha * alpha));
        }
        signalTexture.Apply();
        signalSprite = Sprite.Create(signalTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    void ApplyPulse(Vector3 position)
    {
        var affected = new HashSet<Health>();
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(position, radius))
        {
            Health health = hit.GetComponentInParent<Health>();
            if (!health || !health.CompareTag("Enemy") || !affected.Add(health)) continue;
            if (health == armoredTarget) health.TakeDamage(armorDamage);
            else health.ShutDownEnemy();
        }
        ClearPulseVisuals();
        pulseRing = MakeRing("Shutdown pulse", out pulseLine);
        pulseRing.transform.position = position;
        echoRing = MakeRing("Shutdown echo", out echoLine);
        echoRing.transform.position = position;
        pulseFlash = new GameObject("Shutdown flash");
        pulseFlash.transform.position = position;
        flashRenderer = pulseFlash.AddComponent<SpriteRenderer>();
        flashRenderer.sprite = signalSprite;
        flashRenderer.sortingLayerName = "Effects";
        flashRenderer.sortingOrder = 26;
        pulseElapsed = 0f;
    }

    GameObject MakeRing(string name, out LineRenderer line)
    {
        if (!lineMaterial) lineMaterial = new Material(Shader.Find("Sprites/Default"));
        var obj = new GameObject(name);
        line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial;
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = 64;
        line.widthMultiplier = 0.045f;
        line.startColor = line.endColor = new Color(0.2f, 1f, 0.85f, 0.85f);
        line.sortingLayerName = "Effects";
        line.sortingOrder = 25;
        return obj;
    }

    static void DrawCircle(LineRenderer line, float size)
    {
        for (int i = 0; i < 64; i++)
        {
            float angle = i * Mathf.PI * 2f / 64f;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * size, Mathf.Sin(angle) * size, 0f));
        }
    }

    void UpdatePulse()
    {
        if (!pulseRing) return;
        pulseElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(pulseElapsed / PulseDuration);
        DrawCircle(pulseLine, Mathf.Lerp(0.15f, radius, t));
        pulseLine.startColor = pulseLine.endColor = new Color(0.2f, 1f, 0.85f, 1f - t);
        float echo = Mathf.Clamp01((t - 0.2f) / 0.8f);
        DrawCircle(echoLine, Mathf.Lerp(0.05f, radius * 0.85f, echo));
        echoLine.startColor = echoLine.endColor = new Color(0.65f, 1f, 0.95f, (1f - echo) * 0.7f);
        pulseFlash.transform.localScale = Vector3.one * Mathf.Lerp(radius * 1.2f, 0.2f, t);
        flashRenderer.color = new Color(0.7f, 1f, 0.95f, 1f - t);
        if (t >= 1f) ClearPulseVisuals();
    }

    void ClearPulseVisuals()
    {
        if (pulseRing) Destroy(pulseRing);
        if (echoRing) Destroy(echoRing);
        if (pulseFlash) Destroy(pulseFlash);
        pulseRing = echoRing = pulseFlash = null;
    }

    void StopAiming()
    {
        aiming = false;
        if (aimRing) Destroy(aimRing);
        aimRing = null;
    }

    void OnDisable()
    {
        StopAiming();
        foreach (Signal signal in signals)
        {
            if (signal.visual) Destroy(signal.visual);
            if (signal.trail) Destroy(signal.trail.gameObject);
        }
        signals.Clear();
        ClearPulseVisuals();
    }

    void OnDestroy()
    {
        if (lineMaterial) Destroy(lineMaterial);
        if (signalSprite) Destroy(signalSprite);
        if (signalTexture) Destroy(signalTexture);
    }

    void OnGUI()
    {
        if (Time.timeScale == 0f) return;
        GUI.Box(new Rect(15, 90, 230, 30), "Shutdown: " + charges + " / " + capacity + "  [J]");
        if (!aiming) return;
        GUI.Box(new Rect(15, 123, 230, 30), "LMB: confirm   RMB: cancel");
        if (!Camera.main) return;
        Vector3 screen = Camera.main.WorldToScreenPoint(target);
        float x = screen.x, y = Screen.height - screen.y;
        Color previous = GUI.color;
        GUI.color = new Color(0.2f, 1f, 0.85f);
        GUI.DrawTexture(new Rect(x - 9, y - 1, 18, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - 1, y - 9, 2, 18), Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
