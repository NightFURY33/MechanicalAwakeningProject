using UnityEngine;
using TMPro;

// Local encounter logic. The other levels keep their shared prefabs unchanged.
public class DesertCheckpoint : MonoBehaviour
{
    public PlayerShooting pilot;
    public Health relay;
    public Health[] drones;
    public GameObject roadblock, lastGate, exit, marker;
    public Transform routePointer;
    public GameObject keys, mouse, melee;
    public TMP_Text instruction;
    public Sprite blast, smoke;
    public AudioSource effects;
    public AudioClip shot, impact, unlock, collect, hurt;
    public GameObject[] supplies;

    Health health;
    int rounds, hp, remaining;
    bool cleared, engaged;
    float reserveAt;

    // Use the actual pickup artwork and the existing HUD panel in this scene.
    UnityEngine.UI.Image pickupIcon;
    TMP_Text ammoNote, healthNote;
    float ammoUntil, healthUntil;
    bool[] wasActive;
    bool[] isMedkit;

    TMP_Text PickupNote(string label, Color tint)
    {
        var hud = instruction.canvas.transform;
        var row = new GameObject(label, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var rect = (RectTransform)row.transform;
        rect.SetParent(hud, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2(325, 54);
        var bg = row.GetComponent<UnityEngine.UI.Image>();
        var card = instruction.transform.parent.GetComponent<UnityEngine.UI.Image>();
        bg.sprite = card.sprite;
        bg.type = card.type;
        bg.color = new Color32(32,44,57,250);
        bg.raycastTarget = false;
        var note = Instantiate(tally, rect);
        note.rectTransform.sizeDelta = rect.sizeDelta;
        note.rectTransform.anchoredPosition = Vector2.zero;
        note.color = tint;
        note.gameObject.SetActive(true);
        row.SetActive(false);
        return note;
    }

    void SetupSupplies()
    {
        pickupIcon = Instantiate(direction.GetComponentInChildren<UnityEngine.UI.Image>(true), direction.transform.parent);
        pickupIcon.name = "Pickup preview";
        pickupIcon.rectTransform.anchoredPosition = ((RectTransform)direction.transform).anchoredPosition;
        pickupIcon.rectTransform.sizeDelta = new Vector2(118, 105);
        pickupIcon.preserveAspect = true;
        pickupIcon.color = Color.white;
        pickupIcon.gameObject.SetActive(false);
        ammoNote = PickupNote("Ammo received", new Color(1f, .82f, .36f));
        healthNote = PickupNote("Health restored", new Color(.54f, 1f, .76f));
        wasActive = new bool[supplies.Length];
        isMedkit = new bool[supplies.Length];
        for (int i = 0; i < supplies.Length; i++)
        {
            if (!supplies[i]) continue;
            wasActive[i] = supplies[i].activeSelf;
            isMedkit[i] = supplies[i].name.StartsWith("HealthPickup");
        }
    }

    void ShowPickups()
    {
        for (int i = 0; i < supplies.Length; i++)
        {
            if (!wasActive[i] || !supplies[i] || supplies[i].activeSelf) continue;
            wasActive[i] = false;
            if (isMedkit[i])
            {
                int restored = health.CurrentHealth - hp;
                healthNote.text = restored > 0 ? "+ " + restored + " HP   /   REPAIRED" : "REPAIR KIT USED";
                healthUntil = Time.time + 2.2f;
            }
            else
            {
                ammoNote.text = "+ 10 ROUNDS";
                ammoUntil = Time.time + 2.2f;
            }
        }
        bool ammoVisible = Time.time < ammoUntil;
        ammoNote.transform.parent.gameObject.SetActive(ammoVisible);
        healthNote.transform.parent.gameObject.SetActive(Time.time < healthUntil);
        ((RectTransform)ammoNote.transform.parent).anchoredPosition = new Vector2(30, -182);
        ((RectTransform)healthNote.transform.parent).anchoredPosition = new Vector2(30, ammoVisible ? -244 : -182);
    }

    bool SupplyHint(Vector3 pos)
    {
        int best = -1;
        float limit = 3.6f * 3.6f;
        for (int i = 0; i < supplies.Length; i++)
        {
            if (!supplies[i] || !supplies[i].activeSelf) continue;
            float sq = (supplies[i].transform.position - pos).sqrMagnitude;
            if (sq >= limit) continue;
            best = i;
            limit = sq;
        }
        if (best < 0) return false;
        pickupIcon.sprite = supplies[best].GetComponent<SpriteRenderer>().sprite;
        if (!isMedkit[best])
            Hint(Cue.Supply, "Ammo box   +10 rounds", "Walk over the <b><color=#A03D0C>green box</color></b> to collect 10 rounds.\nCheck your ammo count below the health bar.");
        else if (health.CurrentHealth >= health.MaxHealth)
            Hint(Cue.Medical, "Repair kit   ·   Full health", "Your health is full. The kit <b><color=#006650>stays here</color></b>.\nCome back after taking damage to use it.");
        else
            Hint(Cue.Medical, "Repair kit   +" + Mathf.Min(5, health.MaxHealth - health.CurrentHealth) + " HP", "Walk over the <b><color=#006650>red and white kit</color></b> for up to 5 HP.\nIt only heals missing health and works once.");
        return true;
    }


    void Start()
    {
        health = pilot.GetComponent<Health>();
        rounds = pilot.Ammo;
        hp = health.CurrentHealth;
        remaining = drones.Length;
        SetupSupplies();
        relay.Died += OpenRange;
        foreach (var drone in drones)
        {
            var unit = drone;
            unit.Died += () => {
                Burst(unit.transform.position);
                if (--remaining == 0)
                {
                    lastGate.SetActive(false);
                    exit.SetActive(true);
                    effects.PlayOneShot(unlock);
                }
            };
        }
    }

    void OpenRange()
    {
        Burst(relay.transform.position);
        roadblock.SetActive(false);
        marker.SetActive(false);
        cleared = true;
        effects.PlayOneShot(unlock);
    }

    void Burst(Vector3 pos)
    {
        effects.PlayOneShot(impact, .65f);
        StartCoroutine(Fade(pos));
    }

    System.Collections.IEnumerator Fade(Vector3 pos)
    {
        var r = new GameObject("Scrap").AddComponent<SpriteRenderer>();
        r.transform.position = pos;
        r.sortingLayerName = "Effects";
        r.sprite = blast;
        for (float t = 0; t < .45f; t += Time.deltaTime)
        {
            if (t > .1f) r.sprite = smoke;
            r.transform.localScale = Vector3.one * (1 + 2*t);
            r.color = new Color(1,1,1,1-t/.45f);
            yield return null;
        }
        Destroy(r.gameObject);
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0 || health.IsDead) return;
        Vector3 pos = pilot.transform.position;
        ShowPickups();
        float y = pos.y;
        if (rounds > pilot.Ammo) effects.PlayOneShot(shot, .36f);
        if (rounds < pilot.Ammo || hp < health.CurrentHealth) effects.PlayOneShot(collect);
        if (hp > health.CurrentHealth) effects.PlayOneShot(hurt);
        rounds = pilot.Ammo;
        hp = health.CurrentHealth;
        if (rounds > 0) reserveAt = Time.time + (cleared ? 4 : 2);
        // Leave a small reserve so missed shots cannot strand the player.
        if (remaining > 0 && rounds == 0 && Time.time > reserveAt)
        {
            pilot.AddAmmo(4);
            reserveAt = Time.time + 2;
        }
        if (!engaged && y > 23.5f)
        {
            engaged = true;
            foreach (var bot in drones) if (bot) bot.GetComponent<EnemyChase>().enabled = true;
        }
        Health nearest = null;
        float distance = float.MaxValue;
        foreach (var bot in drones)
        {
            if (!bot || bot.IsDead) continue;
            float sq = (pos - bot.transform.position).sqrMagnitude;
            if (sq < distance)
            {
                distance = sq;
                nearest = bot;
            }
        }

        bool behind = nearest && nearest.transform.position.y < y - 3;
        bool point = engaged && nearest && distance > 15 && (behind || y > 61 || distance < 52);
        routePointer.gameObject.SetActive(point);
        if (point)
        {
            Vector3 dir = (nearest.transform.position - pos).normalized;
            routePointer.position = pos + dir * (1.55f + .08f * Mathf.Sin(Time.time * 4));
            routePointer.up = dir;
        }
        if (lastCount != remaining)
        {
            lastCount = remaining;
            tally.text = (drones.Length - remaining) + " / " + drones.Length + "   CLEARED";
        }
        tally.transform.parent.gameObject.SetActive(engaged && remaining > 0);
        DisplayGuide(pos, distance, behind);
    }

    public TMP_Text heading, tally, place;
    public GameObject direction, success, lanes, depot;
    public CanvasGroup field;
    public UnityEngine.UI.Image plate;

    int lastCount = -1;
    float hideAfter = float.PositiveInfinity;
    readonly System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>();
    enum Cue { Move, Shoot, Strike, North, Done, Supply, Medical, Depot, Fork }

    void DisplayGuide(Vector3 position, float distance, bool behind)
    {
        float y = position.y;
        string region = y < 9.2f ? "OUTPOST" : y < 16 ? "RANGE" :
            y < 29 ? "DEPOT" : y < 47 ? "SALVAGE" :
            y < 62 ? "CONVOY" : y < 88 ? "GARAGE" : "NORTH GATE";
        if (place.text != region) place.text = region;
        if (remaining == 0 || distance < 9f || !SupplyHint(position)) Guide(y, distance, behind);

        var rect = (RectTransform)field.transform;
        float width = ((RectTransform)rect.parent).rect.width;
        float scale = Mathf.Clamp01((width - 40f) / rect.sizeDelta.x);
        rect.localScale = Vector3.one * scale;
        field.alpha = Mathf.MoveTowards(field.alpha, Time.time < hideAfter ? 1f : 0f, Time.deltaTime * 7);
        float margin = rounds == 0 ? Mathf.Max(38, 72 / instruction.canvas.scaleFactor) : 30;
        rect.anchoredPosition = new Vector2(0, margin + rect.rect.height * 0.5f * scale - 10 * (1 - field.alpha));
    }

    void Hint(Cue cue, string title, string body, bool brief = false)
    {
        if (instruction.text == body && heading.text == title) return;
        bool repeated = brief && !seen.Add(title);
        hideAfter = brief ? Time.time + (repeated ? 0f : 6f) : float.PositiveInfinity;
        field.alpha = repeated ? 0f : 1f;
        pickupIcon.gameObject.SetActive(cue == Cue.Supply || cue == Cue.Medical);
        lanes.SetActive(cue == Cue.Fork);
        depot.SetActive(cue == Cue.Depot);
        keys.SetActive(cue == Cue.Move);
        mouse.SetActive(cue == Cue.Shoot);
        melee.SetActive(cue == Cue.Strike);
        direction.SetActive(cue == Cue.North);
        success.SetActive(cue == Cue.Done);
        bool medical = cue == Cue.Medical;
        Color accent = medical || cue == Cue.Done ? new Color32(115,237,197,255)
            : cue == Cue.Strike ? new Color32(255,141,104,255) : new Color32(255,204,95,255);
        plate.color = accent;
        place.color = medical || cue == Cue.Done ? new Color32(6,105,86,255)
            : cue == Cue.Strike ? new Color32(166,49,28,255) : new Color32(145,69,24,255);
        heading.text = title;
        instruction.text = body;
    }

    void Guide(float y, float distance, bool behind)
    {
        if (rounds == 0 && !cleared)
            Hint(Cue.Shoot, "Reloading", "Four rounds will load in <b><color=#A03D0C>two seconds</color></b>.\nAim at the red barrel before you fire again.");
        else if (remaining > 0 && rounds == 0)
            Hint(Cue.Strike, "Out of ammo", "Back away while the next four rounds load.\nPress <b><color=#A92719>F</color></b> to strike a robot within reach.");
        else if (!cleared && y < 9.2f)
            Hint(Cue.Move, "Follow the white arrows", "Use <b><color=#A03D0C>W A S D</color></b> to move. Hold two keys to go diagonally.\nFollow the road up and turn right at the cones.");
        else if (!cleared)
            Hint(Cue.Shoot, "Open the roadblock", "Aim at the <b><color=#A03D0C>red barrel</color></b> under the yellow arrow.\nClick the <b><color=#A03D0C>left mouse button</color></b> to open the gate.");
        else if (remaining == 0)
            Hint(Cue.Done, "Road clear", "The north gate is open. Walk onto the <b><color=#006650>yellow arrow</color></b>\nbetween the lights to enter Level 2.");
        else if (y < 16 && !engaged)
            Hint(Cue.Done, "Gate open", "Walk through the gap, then <b><color=#006650>turn left</color></b>.\nFollow the tire tracks to the supply post.");
        else if (!engaged && supplies[0] && supplies[0].activeSelf && y < 22.9f)
            Hint(Cue.Depot, "Stock up at the tents", "Walk over a <b><color=#A03D0C>green box</color></b> for 10 rounds.\nA <b><color=#006650>red and white kit</color></b> restores up to 5 HP.");
        else if (!engaged)
            Hint(Cue.Shoot, "Watch the next bend", "Red robots chase you when you get close.\nHold the <b><color=#A03D0C>left mouse button</color></b> to fire as you move.");
        else if (distance < 4f)
            Hint(Cue.Strike, "Break away", "Press <b><color=#A92719>F</color></b> to strike a robot at close range.\nStep away before it hits you again.");
        else if (behind && distance > 15)
            Hint(Cue.Shoot, "Check behind you", "A robot is still active. Follow the <b><color=#A03D0C>yellow pointer</color></b>.\nMove around cover to get a clear shot.");
        else if (distance < 30)
            Hint(Cue.Shoot, "Keep your distance", "Move as you fire. Each robot takes <b><color=#A03D0C>three hits</color></b>.\nWatch your health and ammo in the top left.", true);
        else if (y < 29)
            Hint(Cue.North, "First patrol", "Take the bend to the right and head north.\nClear <b><color=#A03D0C>all ten robots</color></b> to open the north gate.", true);
        else if (y < 38)
            Hint(Cue.Fork, "Choose a lane", "<b><color=#A03D0C>Left</color></b> has two robots and extra supplies. <b><color=#A03D0C>Right</color></b> has one.\nCross between the wrecks to clear both lanes.");
        else if (y < 47)
            Hint(Cue.North, "Rejoin the road", "Follow the arrows to the <b><color=#A03D0C>center lane</color></b>.\nLook for any robots left on the other side.", true);
        else if (y < 62)
            Hint(Cue.North, "Convoy wreck", "Follow the road left past the stranded cars.\nUse the gaps between crates to line up a shot.", true);
        else if (y < 79)
            Hint(Cue.North, "Past the garage", "Follow the bend around the <b><color=#A03D0C>blue tents</color></b>.\nCheck the right shoulder for spare rounds.", true);
        else
            Hint(Cue.Shoot, "Clear the north gate", "Use the open ground to dodge the last patrol.\nFollow the <b><color=#A03D0C>yellow pointer</color></b> to the nearest robot.", true);
    }
}
