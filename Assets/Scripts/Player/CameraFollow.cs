using UnityEngine;

// Attach to the camera or to the player. Use only one follower per scene.
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public BoxCollider2D mapBounds;
    public float smoothTime = 0.12f;
    Camera view;
    Vector3 velocity;

    void LateUpdate()
    {
        if (!view) view = Camera.main;
        if (!target) target = GameObject.FindWithTag("Player")?.transform;
        if (!view || !target) return;
        Vector3 pos = view.transform.position;
        Vector3 goal = target.position;
        goal.z = pos.z;
        pos = Vector3.SmoothDamp(pos, goal, ref velocity, smoothTime);
        if (mapBounds)
        {
            var b = mapBounds.bounds;
            float h = view.orthographicSize;
            float w = h * view.aspect;
            pos.x = b.extents.x <= w ? b.center.x : Mathf.Clamp(pos.x, b.min.x+w, b.max.x-w);
            pos.y = b.extents.y <= h ? b.center.y : Mathf.Clamp(pos.y, b.min.y+h, b.max.y-h);
        }
        view.transform.position = pos;
    }
}
