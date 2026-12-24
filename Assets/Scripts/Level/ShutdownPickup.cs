using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class ShutdownPickup : MonoBehaviour
{
    [SerializeField, Min(1)] int charges = 1;
    bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        ShutdownTargeting targeting = other.GetComponentInParent<ShutdownTargeting>();
        if (!targeting || !targeting.AddCharges(charges)) return;
        collected = true;
        Destroy(gameObject);
    }
}
