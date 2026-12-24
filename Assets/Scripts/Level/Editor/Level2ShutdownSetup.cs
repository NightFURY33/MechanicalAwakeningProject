#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level2ShutdownSetup
{
    const string PickupPath = "Assets/Prefabs/Common/ShutdownCell.prefab";
    const string AmmoPath = "Assets/Prefabs/Common/AmmoPickup.prefab";
    const string HealthPath = "Assets/Prefabs/Common/HealthPickup.prefab";

    [MenuItem("Tools/Level 2/3 - Add Shutdown Cell")]
    static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Level2.unity" ||
            scene.isDirty || SceneManager.sceneCount != 1)
        {
            EditorUtility.DisplayDialog("Level 2", "Open only Level2 and save it before running setup.", "OK");
            return;
        }
        var players = new List<PlayerMovement>();
        var ammo = new List<PickupItem>();
        var health = new List<PickupItem>();
        int existing = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            players.AddRange(root.GetComponentsInChildren<PlayerMovement>(true));
            existing += root.GetComponentsInChildren<ShutdownPickup>(true).Length;
            foreach (PickupItem pickup in root.GetComponentsInChildren<PickupItem>(true))
            {
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(pickup.gameObject);
                if (path == AmmoPath) ammo.Add(pickup);
                if (path == HealthPath) health.Add(pickup);
            }
        }
        if (players.Count != 1 || ammo.Count == 0 || health.Count == 0 || existing > 0)
        {
            EditorUtility.DisplayDialog("Level 2",
                "Setup needs one player, existing ammo and health pickups, and no existing shutdown cells.", "OK");
            return;
        }
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PickupPath);
        if (!prefab)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Level2/Generated/ShutdownCell.png");
            if (!sprite)
            {
                EditorUtility.DisplayDialog("Level 2", "ShutdownCell sprite has not been imported.", "OK");
                return;
            }
            var temp = new GameObject("ShutdownCell");
            var renderer = temp.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = "Objects";
            renderer.sortingOrder = 1;
            var collider = temp.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.45f;
            temp.AddComponent<ShutdownPickup>();
            prefab = PrefabUtility.SaveAsPrefabAsset(temp, PickupPath);
            Object.DestroyImmediate(temp);
            if (!prefab) return;
        }
        if (!players[0].GetComponent<ShutdownTargeting>())
            Undo.AddComponent<ShutdownTargeting>(players[0].gameObject);

        int placed = 0;
        foreach (PickupItem box in ammo)
        {
            PickupItem nearest = null;
            float distance = 3f;
            foreach (PickupItem repair in health)
            {
                float d = Vector2.Distance(box.transform.position, repair.transform.position);
                if (d < distance) { distance = d; nearest = repair; }
            }
            if (!nearest) continue;
            var cell = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(cell, "Place shutdown cell");
            Vector3 midpoint = (box.transform.position + nearest.transform.position) * 0.5f;
            cell.transform.position = new Vector3(midpoint.x, midpoint.y - 1f, 0f);
            placed++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("Level 2", "Shutdown cells placed near supply pairs: " + placed +
            ". Move them in Scene view if needed.", "OK");
    }
}
#endif
