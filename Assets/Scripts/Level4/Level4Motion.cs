using UnityEngine;

// Shared only by Level 4 units. No changes to the group's movement scripts.
public static class Level4Motion
{
    public static bool CanMove(Collider2D body, Vector2 destination, LayerMask blockers)
    {
        if (!body || !body.enabled) return false;
        Physics2D.SyncTransforms();
        Bounds bounds = body.bounds;
        Vector2 delta = destination - (Vector2)body.transform.position;
        Vector2 center = bounds.center;
        Vector2 size = new Vector2(Mathf.Max(.02f, bounds.size.x - .04f),
                                  Mathf.Max(.02f, bounds.size.y - .04f));
        // Check the complete corridor and the destination, ignoring our own colliders.
        if (delta.sqrMagnitude > .000001f)
        {
            foreach (RaycastHit2D hit in Physics2D.BoxCastAll(center, size, 0f,
                         delta.normalized, delta.magnitude, blockers))
                if (Blocks(hit.collider, body)) return false;
        }
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center + delta, size, 0f, blockers))
            if (Blocks(hit, body)) return false;
        return true;
    }

    private static bool Blocks(Collider2D hit, Collider2D own)
    {
        return hit != null && !hit.isTrigger && hit != own &&
               !hit.transform.IsChildOf(own.transform);
    }
}
