#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level2ParkPeople
{
    static bool placing;
    static readonly string[] Names = { "DogWalker", "Photographer", "Jogger", "Couple", "Barista", "Guitarist" };
    static readonly Vector2[] Offsets = {
        new Vector2(-3.5f, 0.8f), new Vector2(-1.7f, -0.8f), new Vector2(0f, 1f),
        new Vector2(2f, 0.8f), new Vector2(3.7f, -0.7f), new Vector2(0.1f, -1.1f)
    };

    [MenuItem("Tools/Level 2/Place Park People")]
    static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path != "Assets/Scenes/Level2.unity")
        {
            EditorUtility.DisplayDialog("Level 2", "Open Level2 and exit Play mode first.", "OK");
            return;
        }
        placing = true;
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.duringSceneGui += OnSceneGUI;
        if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Focus();
        SceneView.RepaintAll();
    }

    static void Stop()
    {
        placing = false;
        SceneView.duringSceneGui -= OnSceneGUI;
        SceneView.RepaintAll();
    }

    static void OnSceneGUI(SceneView view)
    {
        if (!placing) return;
        if (SceneManager.GetActiveScene().path != "Assets/Scenes/Level2.unity") { Stop(); return; }
        Event e = Event.current;
        if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { e.Use(); Stop(); return; }
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        if (!new Plane(Vector3.forward, Vector3.zero).Raycast(ray, out float distance)) return;
        Vector3 point = ray.GetPoint(distance);
        point.z = 0f;
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
        Handles.color = new Color(0.2f, 1f, 0.8f, 0.9f);
        foreach (Vector2 offset in Offsets)
            Handles.DrawWireDisc(point + new Vector3(offset.x, offset.y, 0), Vector3.forward, 0.35f);
        Handles.Label(point + Vector3.up * 2.1f, "Click to place park people  |  Esc to cancel");
        if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
        {
            Place(point);
            e.Use();
            Stop();
        }
        if (e.type == EventType.MouseMove) view.Repaint();
    }

    static void Place(Vector3 center)
    {
        var sprites = new Sprite[Names.Length];
        for (int i = 0; i < Names.Length; i++)
        {
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level2/ParkPeople/" + Names[i] + ".png");
            if (!sprites[i]) { Debug.LogError("Missing park sprite: " + Names[i]); return; }
        }
        var group = new GameObject("ParkPeople");
        Undo.RegisterCreatedObjectUndo(group, "Place park people");
        group.transform.position = center;
        for (int i = 0; i < Names.Length; i++)
        {
            var person = new GameObject(Names[i]);
            Undo.RegisterCreatedObjectUndo(person, "Place park visitor");
            person.transform.SetParent(group.transform, false);
            person.transform.localPosition = new Vector3(Offsets[i].x, Offsets[i].y, 0f);
            var renderer = person.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[i];
            renderer.sortingLayerName = "Characters";
            renderer.sortingOrder = -5;
        }
        Selection.activeGameObject = group;
        EditorSceneManager.MarkSceneDirty(group.scene);
    }
}
#endif
