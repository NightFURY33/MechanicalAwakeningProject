using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Scene-local, runtime-created presentation. No shared assets or ProjectSettings edits.
[DefaultExecutionOrder(1000)]
public class Level4BattleFeedback : MonoBehaviour
{
    [Header("Presentation")]
    public bool enableCameraShake = true;
    [Range(0f, .25f)] public float shakeScale = .12f;
    [InspectorName("Enable Library Audio")] public bool enableGeneratedAudio = true;
    [Range(0f,1f)] public float cueVolume = .42f;

    private Health player;
    private int previousHp;
    private Camera view, shakenCamera;
    private Vector3 appliedOffset;
    private BoxCollider2D mapBounds;
    private float shakeTime, shakeDuration, shakeStrength;
    private float flash;
    private float bannerTime, bannerDuration;
    private bool ready, victoryStarted, audioPaused;
    private GameObject overlay, banner;
    private CanvasGroup bannerGroup;
    private TextMeshProUGUI heading, detail;
    private readonly List<Image> hitEdges = new List<Image>();
    private AudioSource audioSource, ambienceSource;
    private float nextSpawnCue;
    private PlayerShooting shooting;
    private int previousAmmo;
    private AudioClip warning, impact, alarm, scan, phase, victory, hurt, spawn, shot, pickup;
    private Sprite ringSprite;
    private readonly List<GameObject> effects = new List<GameObject>();

    public void Initialize(Health target)
    {
        if (ready) return;
        player = target;
        previousHp = target != null ? target.CurrentHealth : 0;
        view = Camera.main;
        CameraFollow follow = FindObjectOfType<CameraFollow>();
        if (follow != null) mapBounds = follow.mapBounds;
        CreateOverlay();
        CreateRing();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        // All clips are licensed Kenney library assets, loaded without synthesizing audio.
        warning = LibraryClip("warning");
        impact = LibraryClip("impact");
        alarm = LibraryClip("alarm");
        scan = LibraryClip("scan");
        phase = LibraryClip("phase");
        victory = LibraryClip("victory");
        hurt = LibraryClip("hurt");
        spawn = LibraryClip("spawn");
        shot = LibraryClip("shot");
        pickup = LibraryClip("pickup");
        shooting = target != null ? target.GetComponent<PlayerShooting>() : null;
        previousAmmo = shooting != null ? shooting.Ammo : 0;
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.loop = true;
        ambienceSource.volume = Mathf.Clamp01(cueVolume * .24f);
        ambienceSource.clip = LibraryClip("ambient");
        if (enableGeneratedAudio && ambienceSource.clip != null) ambienceSource.Play();
        ready = true;
    }

    public void GuardianArrival(Vector2 at)
    {
        Banner("GUARDIAN ONLINE", "Mechanical defense protocol activated", new Color(.35f,.88f,1f), 2.2f);
        Ring(at, 3.2f, new Color(.25f,.9f,1f), 1.1f);
        Cue(alarm); Shake(.8f,.45f);
    }

    public void PhaseShift(Vector2 at)
    {
        Banner("OVERDRIVE", "Faster pursuit  /  Reinforcements accelerated", new Color(1f,.35f,.22f), 1.8f);
        Ring(at, 5f, new Color(1f,.28f,.12f), .95f);
        Cue(phase); Shake(1f,.55f);
    }

    public void SlamImpact(Vector2 at, float radius)
    {
        Ring(at, radius, new Color(1f, .42f, .08f), .38f);
        Shake(1f, .32f);
    }

    public void ScanStarted() => Cue(scan);

    public void SignalTransmitted(Vector2 at)
    {
        Banner("SIGNAL TRANSMITTED", "Guardian reinforcement signal acknowledged", new Color(1f,.76f,.25f), 1.3f);
        Ring(at, 2.5f, new Color(1f,.76f,.25f), .65f);
        Cue(alarm);
    }

    public void SpawnWarning(Vector2 at, float duration)
    {
        Ring(at, .9f, new Color(1f,.34f,.16f), duration, true);
        if (Time.time >= nextSpawnCue)
        {
            Cue(spawn);
            nextSpawnCue = Time.time + .65f;
        }
    }

    public void AttackWarning(bool synthesize) { if (synthesize) Cue(warning); }
    public void Impact(bool synthesize) { if (synthesize) Cue(impact); Shake(.45f,.18f); }

    public void BossDefeated(Vector2 at)
    {
        if (victoryStarted) return;
        victoryStarted = true;
        if (ambienceSource != null) ambienceSource.Stop();
        Banner("CORE COLLAPSE", "Mechanical guardian neutralized", new Color(.5f,1f,.83f), 1.1f);
        Ring(at, 6f, new Color(.5f,1f,.83f), .85f);
        Ring(at, 3f, new Color(1f,.76f,.3f), .55f);
        Cue(victory); Shake(1f,.7f);
        StartCoroutine(VictoryAfterEffects());
    }

    private IEnumerator VictoryAfterEffects()
    {
        yield return new WaitForSeconds(.95f);
        if (player != null && !player.IsDead && GameScreens.Instance != null)
            GameScreens.Instance.ShowVictory();
    }

    private void Update()
    {
        // Remove last frame's temporary offset BEFORE CameraFollow's LateUpdate,
        // so smoothing never accumulates a shake displacement.
        RestoreCamera();
        if (!ready) return;
        bool paused = Time.timeScale == 0f;
        if (audioSource != null && paused != audioPaused)
        {
            if (paused)
            {
                audioSource.Pause();
                if (ambienceSource != null) ambienceSource.Pause();
            }
            else
            {
                audioSource.UnPause();
                if (ambienceSource != null && !victoryStarted && player != null && !player.IsDead)
                    ambienceSource.UnPause();
            }
            audioPaused = paused;
        }
        if (paused) return;

        if (player != null)
        {
            int hp = player.CurrentHealth;
            if (hp < previousHp && !player.IsDead)
            {
                flash = .68f;
                Shake(.85f,.28f);
                Cue(hurt);
            }
            if (hp > previousHp) Cue(pickup);
            previousHp = hp;
        }
        if (shooting != null)
        {
            int ammo = shooting.Ammo;
            if (ammo < previousAmmo) CueQuiet(shot, .50f);
            if (ammo > previousAmmo) Cue(pickup);
            previousAmmo = ammo;
        }
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.6f);
        foreach (Image edge in hitEdges)
            if (edge != null) edge.color = new Color(1f,.08f,.04f,flash * .48f);

        if (bannerTime > 0f)
        {
            bannerTime -= Time.deltaTime;
            float elapsed = bannerDuration - bannerTime;
            bannerGroup.alpha = Mathf.Clamp01(Mathf.Min(elapsed / .13f, bannerTime / .30f));
            if (bannerTime <= 0f) banner.SetActive(false);
        }
        shakeTime = Mathf.Max(0f, shakeTime - Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (!ready || !enableCameraShake || shakeTime <= 0f || Time.timeScale == 0f) return;
        if (view == null) view = Camera.main;
        if (view == null) return;
        float amplitude = shakeScale * shakeStrength * Mathf.Clamp01(shakeTime / Mathf.Max(.01f,shakeDuration));
        Vector2 jitter = Random.insideUnitCircle * amplitude;
        Vector3 old = view.transform.position;
        Vector3 next = old + new Vector3(jitter.x,jitter.y,0f);
        if (mapBounds != null)
        {
            Bounds b = mapBounds.bounds;
            float h = view.orthographicSize, w = h * view.aspect;
            next.x = b.extents.x <= w ? b.center.x : Mathf.Clamp(next.x,b.min.x+w,b.max.x-w);
            next.y = b.extents.y <= h ? b.center.y : Mathf.Clamp(next.y,b.min.y+h,b.max.y-h);
        }
        appliedOffset = next - old;
        shakenCamera = view;
        view.transform.position = next;
    }

    private void RestoreCamera()
    {
        if (shakenCamera != null) shakenCamera.transform.position -= appliedOffset;
        appliedOffset = Vector3.zero;
        shakenCamera = null;
    }

    private void Shake(float strength, float duration)
    {
        if (!enableCameraShake) return;
        if (shakeTime > 0f && shakeStrength * shakeTime / Mathf.Max(.01f,shakeDuration) > strength) return;
        shakeStrength = strength;
        shakeTime = shakeDuration = duration;
    }

    private void Cue(AudioClip clip)
    {
        if (enableGeneratedAudio && audioSource != null && clip != null && Time.timeScale > 0f)
            audioSource.PlayOneShot(clip, cueVolume);
    }

    private void CueQuiet(AudioClip clip, float scale)
    {
        if (enableGeneratedAudio && audioSource != null && clip != null && Time.timeScale > 0f)
            audioSource.PlayOneShot(clip, cueVolume * scale);
    }

    private static AudioClip LibraryClip(string key)
    {
        return Resources.Load<AudioClip>("Level4Sounds/" + key);
    }

    private static GameObject RectObject(string name, Transform parent)
    {
        var go = new GameObject(name,typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        if (parent != null) go.transform.SetParent(parent,false);
        return go;
    }

    private void CreateOverlay()
    {
        overlay = RectObject("Level4FeedbackCanvas (Runtime)", null);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(overlay, gameObject.scene);
        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 35;
        CanvasScaler scaler = overlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;

        // Standard Unity UI panels, no generated texture.
        AddHitEdge("HitTop", new Vector2(0f,.97f), Vector2.one);
        AddHitEdge("HitBottom", Vector2.zero, new Vector2(1f,.03f));
        AddHitEdge("HitLeft", new Vector2(0f,.03f), new Vector2(.025f,.97f));
        AddHitEdge("HitRight", new Vector2(.975f,.03f), new Vector2(1f,.97f));

        banner = RectObject("CombatBanner",overlay.transform);
        RectTransform b = banner.GetComponent<RectTransform>();
        b.anchorMin = b.anchorMax = new Vector2(.5f,.5f);
        b.pivot = new Vector2(.5f,.5f);
        b.anchoredPosition = new Vector2(0,155);
        b.sizeDelta = new Vector2(900,130);
        Image panel = banner.AddComponent<Image>(); panel.color = new Color(.035f,.06f,.09f,.80f); panel.raycastTarget=false;
        bannerGroup = banner.AddComponent<CanvasGroup>();
        bannerGroup.interactable = false; bannerGroup.blocksRaycasts = false;
        heading = BannerText("Heading",banner.transform,44,new Vector2(0,28),new Vector2(860,60));
        detail = BannerText("Detail",banner.transform,26,new Vector2(0,-31),new Vector2(860,45));
        detail.color = new Color(.84f,.90f,.95f);
        banner.SetActive(false);
    }

    private void AddHitEdge(string name, Vector2 min, Vector2 max)
    {
        var go = RectObject(name, overlay.transform);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = new Color(1f,.08f,.04f,0f);
        hitEdges.Add(image);
    }

    private TextMeshProUGUI BannerText(string name,Transform parent,float size,Vector2 pos,Vector2 dimensions)
    {
        GameObject go = RectObject(name,parent);
        RectTransform rt=go.GetComponent<RectTransform>();
        rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
        rt.anchoredPosition=pos; rt.sizeDelta=dimensions;
        var label=go.AddComponent<TextMeshProUGUI>();
        label.font=TMP_Settings.defaultFontAsset;
        label.fontSize=size; label.enableAutoSizing=true;
        label.fontSizeMin=16; label.fontSizeMax=size;
        label.alignment=TextAlignmentOptions.Center;
        label.raycastTarget=false;
        return label;
    }

    private void Banner(string headline,string sub,Color color,float duration)
    {
        if (!ready || banner == null) return;
        heading.text=headline; heading.color=color; detail.text=sub;
        bannerTime=bannerDuration=duration;
        bannerGroup.alpha=0f; banner.SetActive(true);
    }

    private void CreateRing()
    {
        ringSprite = Resources.Load<Sprite>("Level4Visuals/circle_03");
    }

    private void Ring(Vector2 at,float radius,Color color,float duration,bool telegraph=false)
    {
        if (!ready || ringSprite==null) return;
        GameObject go=new GameObject("Level4 presentation ring");
        go.transform.position=at;
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=ringSprite;
        sr.sortingLayerName="Effects"; sr.sortingOrder=6;
        effects.Add(go);
        StartCoroutine(AnimateRing(go,sr,radius,color,Mathf.Max(.15f,duration),telegraph));
    }

    private IEnumerator AnimateRing(GameObject go,SpriteRenderer sr,float radius,Color color,float duration,bool telegraph)
    {
        float t=0f;
        while(t<duration && go!=null)
        {
            float p=t/duration;
            go.transform.localScale=Vector3.one*(2f*radius*(telegraph ? 1f : Mathf.Lerp(.35f,1f,p)) / Mathf.Max(.001f,ringSprite.bounds.size.x));
            float alpha = telegraph ? Mathf.Lerp(.5f, .95f, Mathf.PingPong(p*4f,1f)) : .85f*(1f-p);
            sr.color=new Color(color.r,color.g,color.b,alpha);
            t+=Time.deltaTime;
            yield return null;
        }
        effects.Remove(go);
        if(go!=null) Destroy(go);
    }

    private void OnDisable()
    {
        if (overlay != null) overlay.SetActive(false);
        RestoreCamera();
        StopAllCoroutines();
        foreach(GameObject go in effects) if(go!=null) Destroy(go);
        effects.Clear();
        if(audioSource!=null) audioSource.Stop();
        if(ambienceSource!=null) ambienceSource.Stop();
    }

    private void OnEnable()
    {
        if (overlay != null) overlay.SetActive(true);
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay);
        RestoreCamera();
        // Resources are imported project assets. Do not destroy them.
    }
}
