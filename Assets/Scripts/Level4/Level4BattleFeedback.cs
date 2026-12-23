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
    public bool enableGeneratedAudio = true;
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
    private RawImage vignette;
    private AudioSource audioSource;
    private AudioClip warning, impact, alarm, scan, phase, victory, hurt;
    private Texture2D ringTexture, vignetteTexture;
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
        // Original, short synthesized in-game cues, not downloaded music or assets.
        warning = Tone("Warning", .18f, 420f, 720f, 1);
        impact = Tone("Impact", .22f, 120f, 48f, 2);
        alarm = Tone("Guardian alarm", .85f, 330f, 620f, 3);
        scan = Tone("Scan acquire", .16f, 600f, 900f, 1);
        phase = Tone("Overdrive", .72f, 170f, 720f, 2);
        victory = Tone("Core collapse", .95f, 380f, 95f, 2);
        hurt = Tone("Damage", .15f, 140f, 80f, 1);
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
        Banner("OVERDRIVE", "Mobility unlocked  /  Reinforcements accelerated", new Color(1f,.35f,.22f), 1.8f);
        Ring(at, 5f, new Color(1f,.28f,.12f), .95f);
        Cue(phase); Shake(1f,.55f);
    }

    public void MovementCue(Vector2 at, float radius)
    {
        Ring(at, radius, new Color(1f,.72f,.2f), .65f);
        Cue(scan);
    }

    public void ScanStarted() => Cue(scan);

    public void SignalTransmitted(Vector2 at)
    {
        Banner("SIGNAL TRANSMITTED", "Guardian reinforcement signal acknowledged", new Color(1f,.76f,.25f), 1.3f);
        Ring(at, 2.5f, new Color(1f,.76f,.25f), .65f);
        Cue(alarm);
    }

    public void SpawnWarning(Vector2 at, float duration)
        => Ring(at, .9f, new Color(1f,.34f,.16f), duration, true);

    public void AttackWarning(bool synthesize) { if (synthesize) Cue(warning); }
    public void Impact(bool synthesize) { if (synthesize) Cue(impact); Shake(.45f,.18f); }

    public void BossDefeated(Vector2 at)
    {
        if (victoryStarted) return;
        victoryStarted = true;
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
            if (paused) audioSource.Pause(); else audioSource.UnPause();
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
            previousHp = hp;
        }
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 2.6f);
        if (vignette != null) vignette.color = new Color(1f,.08f,.04f,flash);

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

    private AudioClip Tone(string title, float duration, float low, float high, int pulses)
    {
        const int rate = 22050;
        int count = Mathf.CeilToInt(duration * rate);
        float[] samples = new float[count];
        float angle = 0f;
        for (int i=0; i<count; i++)
        {
            float t = i / (float)count;
            float frequency = Mathf.Lerp(low, high, t);
            angle += 2f * Mathf.PI * frequency / rate;
            float envelope = Mathf.Clamp01(t * 24f) * Mathf.Clamp01((1f-t)*8f);
            float gate = .6f + .4f * Mathf.Sin(2f*Mathf.PI*t*pulses);
            samples[i] = (.72f*Mathf.Sin(angle)+.18f*Mathf.Sin(angle*2f))*envelope*gate*.5f;
        }
        AudioClip clip = AudioClip.Create(title,count,1,rate,false);
        clip.SetData(samples,0);
        return clip;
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

        GameObject edge = RectObject("HitVignette",overlay.transform);
        RectTransform rect = edge.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        vignette = edge.AddComponent<RawImage>();
        vignette.raycastTarget = false;
        vignetteTexture = new Texture2D(64,64,TextureFormat.RGBA32,false);
        vignetteTexture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[64*64];
        for(int y=0;y<64;y++) for(int x=0;x<64;x++)
        {
            float e = Mathf.Max(Mathf.Abs(x/63f*2f-1f),Mathf.Abs(y/63f*2f-1f));
            pixels[y*64+x] = new Color(1,1,1,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1f,e)));
        }
        vignetteTexture.SetPixels(pixels); vignetteTexture.Apply();
        vignette.texture = vignetteTexture;
        vignette.color = new Color(1,.08f,.04f,0);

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
        const int n=128;
        ringTexture=new Texture2D(n,n,TextureFormat.RGBA32,false);
        ringTexture.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++)
        {
            float r=new Vector2((x+.5f-n*.5f)/(n*.5f),(y+.5f-n*.5f)/(n*.5f)).magnitude;
            float a=Mathf.Clamp01(1f-Mathf.Abs(r-.90f)/.04f);
            pixels[y*n+x]=new Color(1,1,1,a);
        }
        ringTexture.SetPixels(pixels); ringTexture.Apply();
        ringSprite=Sprite.Create(ringTexture,new Rect(0,0,n,n),new Vector2(.5f,.5f),n);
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
            go.transform.localScale=Vector3.one*(2f*radius*(telegraph ? 1f : Mathf.Lerp(.35f,1f,p)));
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
    }

    private void OnEnable()
    {
        if (overlay != null) overlay.SetActive(true);
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay);
        RestoreCamera();
        if(ringSprite!=null) Destroy(ringSprite);
        if(ringTexture!=null) Destroy(ringTexture);
        if(vignetteTexture!=null) Destroy(vignetteTexture);
        foreach(AudioClip clip in new[]{warning,impact,alarm,scan,phase,victory,hurt})
            if(clip!=null) Destroy(clip);
    }
}
