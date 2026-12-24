using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    public Bullet bullet;
    public Transform firePoint;
    [Min(0)] public int ammo = 30;
    [Min(0.05f)] public float interval = 0.2f;
    public int Ammo => ammo;
    float nextShot;
    ShutdownTargeting shutdownTargeting;

    void Awake() => shutdownTargeting = GetComponent<ShutdownTargeting>();

    public void AddAmmo(int amount)
    {
        if (amount > 0) ammo += amount;
    }

    void Update()
    {
        if (Time.timeScale == 0 || !Camera.main ||
            (shutdownTargeting && shutdownTargeting.SuppressShooting)) return;
        Vector2 aim = Camera.main.ScreenToWorldPoint(Input.mousePosition) - transform.position;
        if (aim.sqrMagnitude < 0.0001f) return;
        firePoint.right = aim.normalized;
        if (!Input.GetMouseButton(0) || ammo <= 0 || Time.time < nextShot) return;
        nextShot = Time.time + interval;
        ammo--;
        Instantiate(bullet, firePoint.position, firePoint.rotation);
    }

    void OnGUI()
    {
        if (ammo == 0 && Time.timeScale > 0)
            GUI.Box(new Rect(Screen.width / 2 - 100, Screen.height - 65, 200, 30), "Out of ammo");
    }
}
