#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level2Setup
{
    const string ScenePath = "Assets/Scenes/Level2.unity";
    const string Art = "Assets/Art/Level2/Generated/";
    const string DoorPath = "Assets/Prefabs/Level2/AutomaticDoor.prefab";

    [MenuItem("Tools/Level 2/1 - Apply Fast Enemy Visual")]
    static void ApplyFastVisual()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ScenePath ||
            scene.isDirty || SceneManager.sceneCount != 1)
        {
            EditorUtility.DisplayDialog("Level 2", "Open only Level2 and save the scene before applying.", "OK");
            return;
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "FastRunner.png");
        if (!sprite)
        {
            EditorUtility.DisplayDialog("Level 2", "FastRunner sprite has not been imported.", "OK");
            return;
        }
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (EnemyChase enemy in root.GetComponentsInChildren<EnemyChase>(true))
        {
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(enemy.gameObject) !=
                "Assets/Prefabs/Units/Enemy_Fast.prefab") continue;
            SpriteRenderer renderer = enemy.GetComponent<SpriteRenderer>();
            if (!renderer) continue;
            Undo.RecordObject(renderer, "Apply Level 2 fast enemy visual");
            renderer.sprite = sprite;
            renderer.color = Color.white;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            EditorUtility.SetDirty(renderer);
            count++;
        }
        if (count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        EditorUtility.DisplayDialog("Level 2", "Updated fast enemies: " + count, "OK");
    }

    [MenuItem("Tools/Level 2/2 - Create Automatic Door Prefab")]
    static void CreateDoor()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(DoorPath))
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(DoorPath);
            EditorGUIUtility.PingObject(Selection.activeObject);
            return;
        }
        Sprite frame = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "DoorFrame.png");
        Sprite panel = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "DoorPanel.png");
        if (!frame || !panel)
        {
            EditorUtility.DisplayDialog("Level 2", "Door sprites have not been imported.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Level2"))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Level2");
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject root = new GameObject("AutomaticDoor");
            SceneManager.MoveGameObjectToScene(root, preview);
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            BoxCollider2D block = root.AddComponent<BoxCollider2D>();
            block.size = new Vector2(24f / 32f, 22f / 32f);
            SlidingDoor door = root.AddComponent<SlidingDoor>();
            Transform left = MakeVisual(root, "LeftPanel", panel, 4, new Vector3(-6f / 32f, 0, 0));
            Transform right = MakeVisual(root, "RightPanel", panel, 4, new Vector3(6f / 32f, 0, 0));
            right.GetComponent<SpriteRenderer>().flipX = true;
            MakeVisual(root, "Frame", frame, 5, Vector3.zero);
            GameObject sensor = new GameObject("PlayerSensor");
            SceneManager.MoveGameObjectToScene(sensor, preview);
            sensor.transform.SetParent(root.transform, false);
            BoxCollider2D trigger = sensor.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.5f, 2.5f);
            SerializedObject data = new SerializedObject(door);
            data.FindProperty("leftPanel").objectReferenceValue = left;
            data.FindProperty("rightPanel").objectReferenceValue = right;
            data.FindProperty("blockingCollider").objectReferenceValue = block;
            data.ApplyModifiedPropertiesWithoutUndo();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, DoorPath);
            Selection.activeObject = saved;
            EditorGUIUtility.PingObject(saved);
        }
        finally { EditorSceneManager.ClosePreviewScene(preview); }
    }

    static Transform MakeVisual(GameObject parent, string name, Sprite sprite, int order, Vector3 position)
    {
        GameObject item = new GameObject(name);
        SceneManager.MoveGameObjectToScene(item, parent.scene);
        item.transform.SetParent(parent.transform, false);
        item.transform.localPosition = position;
        SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Objects";
        renderer.sortingOrder = order;
        return item.transform;
    }
}
#endif
