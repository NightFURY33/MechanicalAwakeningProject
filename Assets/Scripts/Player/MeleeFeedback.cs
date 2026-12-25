using UnityEngine;

// Procedural visuals work before the final character artwork is available.
public class MeleeFeedback : MonoBehaviour
{
    Mesh mesh;
    Material material;
    Transform owner;
    Vector2 direction;
    float radius, duration, elapsed;
    bool impact;
    Vector3[] vertices;
    Color[] colors;
    int[] triangles;
    const int Segments = 28;
    const int Sparks = 8;

    public static MeleeFeedback CreateSweep(Transform owner, Vector2 direction, float radius, float duration)
    {
        var obj = new GameObject("Melee sweep effect");
        var effect = obj.AddComponent<MeleeFeedback>();
        effect.owner = owner;
        effect.direction = direction;
        effect.radius = radius;
        effect.duration = Mathf.Max(0.05f, duration);
        effect.Initialize(false);
        effect.Draw(0f);
        return effect;
    }

    public static void CreateImpact(Vector2 position)
    {
        var obj = new GameObject("Melee impact effect");
        obj.transform.position = new Vector3(position.x, position.y, 0f);
        var effect = obj.AddComponent<MeleeFeedback>();
        effect.duration = 0.22f;
        effect.Initialize(true);
        effect.Draw(0f);
    }

    void Initialize(bool isImpact)
    {
        impact = isImpact;
        int quads = impact ? Sparks : Segments;
        vertices = new Vector3[quads * 4];
        colors = new Color[vertices.Length];
        triangles = new int[quads * 6];
        for (int i = 0; i < quads; i++)
        {
            int v = i * 4, t = i * 6;
            triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
            triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
        }
        mesh = new Mesh { name = "Melee effect mesh" };
        var filter = gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        material = new Material(Shader.Find("Sprites/Default"));
        renderer.sharedMaterial = material;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 30;
    }

    void Update()
    {
        if (!impact && (!owner || !owner.gameObject.activeInHierarchy)) { Destroy(gameObject); return; }
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        Draw(t);
        if (t >= 1f) Destroy(gameObject);
    }

    void Draw(float t)
    {
        if (impact) DrawImpact(t);
        else DrawSweep(t);
        mesh.Clear();
        mesh.vertices = vertices;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
    }

    void DrawSweep(float t)
    {
        if (owner) transform.position = new Vector3(owner.position.x, owner.position.y, 0f);
        float facing = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float progress = 1f - (1f - t) * (1f - t);
        float head = facing - 75f + 150f * progress;
        float fade = 1f - t * t;
        for (int i = 0; i < Segments; i++)
        {
            float a = (float)i / Segments, b = (float)(i + 1) / Segments;
            float angleA = head - 70f * (1f - a), angleB = head - 70f * (1f - b);
            float widthA = 0.22f * Mathf.Sin(a * Mathf.PI), widthB = 0.22f * Mathf.Sin(b * Mathf.PI);
            int v = i * 4;
            vertices[v] = Polar(angleA, radius - widthA);
            vertices[v + 1] = Polar(angleA, radius);
            vertices[v + 2] = Polar(angleB, radius - widthB);
            vertices[v + 3] = Polar(angleB, radius);
            colors[v] = colors[v + 1] = new Color(0.3f, 0.85f, 1f, a * fade);
            colors[v + 2] = colors[v + 3] = new Color(0.75f, 0.98f, 1f, b * fade);
        }
    }

    void DrawImpact(float t)
    {
        for (int i = 0; i < Sparks; i++)
        {
            float angle = i * 360f / Sparks + 12f;
            float inner = 0.05f + t * 0.3f, outer = 0.15f + t * 0.55f;
            int v = i * 4;
            vertices[v] = Polar(angle - 8f * (1f - t), inner);
            vertices[v + 1] = Polar(angle + 8f * (1f - t), inner);
            vertices[v + 2] = Polar(angle - 2f, outer);
            vertices[v + 3] = Polar(angle + 2f, outer);
            for (int j = 0; j < 4; j++) colors[v + j] = new Color(0.8f, 0.96f, 1f, 1f - t);
        }
    }

    static Vector3 Polar(float degrees, float distance)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(radians) * distance, Mathf.Sin(radians) * distance, 0f);
    }

    void OnDestroy()
    {
        if (mesh) Destroy(mesh);
        if (material) Destroy(material);
    }
}
