#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level4SetupWizard
{
    private const string ScenePath = "Assets/Scenes/Level4.unity";
    private const string ScoutPath = "Assets/Prefabs/Level4/ScoutDrone.prefab";
    private static Scene scene;

    [MenuItem("Tools/Level 4/Apply Steps 29-35")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Level 4", "Exit Play mode first.", "OK");
            return;
        }
        scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty || SceneManager.sceneCount != 1)
        {
            EditorUtility.DisplayDialog("Level 4",
                "Open only Assets/Scenes/Level4.unity and save it (Ctrl+S) before running this tool.", "OK");
            return;
        }
        if (InScene<Level4EncounterDirector>().Length != 0 || FindNamed("Level4EncounterManager") != null ||
            FindNamed("Level4Expansion") != null || FindNamed("EnemySpawnPoints") != null ||
            FindNamed("MissionCanvas") != null || FindNamed("ScoutSpawn") != null || FindNamed("MapBounds") != null ||
            AssetDatabase.LoadAssetAtPath<GameObject>(ScoutPath) != null)
        {
            EditorUtility.DisplayDialog("Level 4",
                "An encounter or named setup asset already exists. Stopping to avoid duplicate/overwritten work. Inspect the existing objects.", "OK");
            return;
        }

        Level4BossController boss = InScene<Level4BossController>().SingleOrDefaultSafe();
        Level4BossHUD bossHud = InScene<Level4BossHUD>().SingleOrDefaultSafe();
        Health player = InScene<Health>().Where(h => h.CompareTag("Player")).ToArray().SingleOrDefaultSafe();
        Camera cam = InScene<Camera>().Where(c => c.CompareTag("MainCamera")).ToArray().SingleOrDefaultSafe();
        GameObject ground = FindNamed("Ground_Base") ?? FindNamed("GroundBase");
        string[] wallNames = { "Boundary_Top", "Boundary_Bottom", "Boundary_Left", "Boundary_Right" };
        GameObject[] borders = wallNames.Select(FindNamed).ToArray();
        GameObject chaser = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Units/Enemy_Chaser.prefab");
        GameObject fast = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Units/Enemy_Fast.prefab");
        GameObject circle = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Level4/CircleWarning.prefab");
        GameObject beam = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Level4/BeamWarning.prefab");
        GameObject ammo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Common/AmmoPickup.prefab");
        GameObject health = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Common/HealthPickup.prefab");
        GameObject screens = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/GameScreens.prefab");
        int wall = LayerMask.NameToLayer("Wall"), enemyLayer = LayerMask.NameToLayer("Enemy");
        Sprite square = ground != null ? ground.GetComponent<SpriteRenderer>()?.sprite : null;
        Sprite disk = circle != null ? circle.GetComponentInChildren<SpriteRenderer>(true)?.sprite : null;
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        var gameScreens = InScene<GameScreens>();
        var followers = InScene<CameraFollow>();
        var playerShot = player != null ? player.GetComponent<PlayerShooting>() : null;
        if (boss == null || bossHud == null || player == null || cam == null || !cam.orthographic ||
            ground == null || square == null || disk == null || borders.Any(b => b == null || b.GetComponent<Collider2D>() == null) ||
            chaser == null || fast == null || circle == null || beam == null || ammo == null || health == null || screens == null ||
            chaser.GetComponent<Health>() == null || fast.GetComponent<Health>() == null ||
            circle.GetComponent<Level4WarningMarker>() == null || beam.GetComponent<Level4WarningMarker>() == null ||
            boss.GetComponent<Health>() == null || bossHud.GetComponent<Canvas>() == null ||
            wall < 0 || enemyLayer < 0 || LayerMask.NameToLayer("Player") < 0 || font == null ||
            gameScreens.Length > 1 || followers.Length > 1 || playerShot == null)
        {
            EditorUtility.DisplayDialog("Level 4",
                "Preflight failed. Check Player, Boss, BossCanvas, four Boundary_* colliders, Ground_Base, Main Camera, the shared prefabs, TMP font and layers. Nothing was changed.", "OK");
            return;
        }
        SerializedObject hudCheck = new SerializedObject(bossHud);
        if (hudCheck.FindProperty("healthSlider")?.objectReferenceValue == null)
        {
            EditorUtility.DisplayDialog("Level 4", "BossHUD has no Health Slider. Assign your existing slider first.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Level4"))
        {
            EditorUtility.DisplayDialog("Level 4", "Missing Assets/Prefabs/Level4.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Step 29-35",
            "Expand Level4 only, configure the encounter and add one ScoutDrone prefab. Shared assets will not be edited. A local backup of the saved scene is made first. Continue?",
            "Apply", "Cancel")) return;

        string backupFolder = Path.Combine(Path.GetTempPath(), "MechanicalAwakening_Level4_Backups");
        Directory.CreateDirectory(backupFolder);
        string backup = Path.Combine(backupFolder, "Level4_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".unity");
        File.Copy(Path.GetFullPath(ScenePath), backup);

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Level4 Steps 29-35");
        bool scoutCreated = false;
        try
        {
            // Step 29: expand existing ground and collision walls.
            Transform expansion = NewObject("Level4Expansion").transform;
            Transform scenery = NewObject("CityWhitebox", expansion).transform;
            Transform buildings = NewObject("Buildings", scenery).transform;
            Transform vehicles = NewObject("Vehicles", scenery).transform;
            Transform crates = NewObject("Crates", scenery).transform;
            Transform roads = NewObject("Roads", scenery).transform;

            Resize(ground, Vector2.zero, new Vector2(42, 26));
            SetColor(ground.GetComponent<SpriteRenderer>(), new Color(.31f, .36f, .41f));
            Resize(borders[0], new Vector2(0, 13), new Vector2(42, .5f));
            Resize(borders[1], new Vector2(0, -13), new Vector2(42, .5f));
            Resize(borders[2], new Vector2(-21, 0), new Vector2(.5f, 26));
            Resize(borders[3], new Vector2(21, 0), new Vector2(.5f, 26));
            foreach (GameObject border in borders)
            {
                Undo.RecordObject(border, "Wall Layer");
                border.layer = wall;
                var collider = border.GetComponent<Collider2D>();
                Undo.RecordObject(collider, "Wall Collider");
                collider.enabled = true; collider.isTrigger = false;
            }

            Block("CentralAvenue", roads, square, new Vector2(0,0), new Vector2(6,25), new Color(.22f,.26f,.31f), false);
            Block("CrossStreet", roads, square, Vector2.zero, new Vector2(40,4), new Color(.22f,.26f,.31f), false);
            Block("NorthernPlaza", roads, square, new Vector2(0,9), new Vector2(11,7), new Color(.37f,.42f,.46f), false);
            for (int y = -11; y <= 4; y += 3)
                Block("Lane_" + y, roads, square, new Vector2(0,y), new Vector2(.10f,1.3f), new Color(.78f,.72f,.48f), false);

            Color buildingColor = new Color(.19f,.23f,.28f);
            foreach (int side in new[]{-1,1})
            {
                Block("Building_" + side + "_North", buildings, square, new Vector2(side*16,7.5f), new Vector2(5,4),buildingColor,true);
                Block("Building_" + side + "_South", buildings, square, new Vector2(side*16,-7.5f),new Vector2(5,4),buildingColor,true);
                Block("Building_" + side + "_Upper", buildings, square,new Vector2(side*8,11.5f),new Vector2(4,1.4f),buildingColor,true);
                Block("Car_" + side + "_A", vehicles, square,new Vector2(side*7.5f,-3.8f),new Vector2(2.5f,1.1f),new Color(.35f,.49f,.56f),true);
                Block("Car_" + side + "_B", vehicles, square,new Vector2(side*10,3),new Vector2(2.5f,1.1f),new Color(.48f,.34f,.31f),true);
                Block("Car_" + side + "_C", vehicles, square,new Vector2(side*17.5f,2),new Vector2(1.1f,2.5f),new Color(.36f,.42f,.34f),true);
                Block("Crate_" + side + "_A", crates, square,new Vector2(side*5,-10),new Vector2(1,1),new Color(.68f,.48f,.27f),true);
                Block("Crate_" + side + "_B", crates, square,new Vector2(side*11,-10),new Vector2(1,1),new Color(.68f,.48f,.27f),true);
                Block("Crate_" + side + "_C", crates, square,new Vector2(side*6,5),new Vector2(1,1),new Color(.68f,.48f,.27f),true);
            }
            // Move the four known original obstacles, without deleting or replacing game objects.
            Vector2[] oldPositions = {new Vector2(-10,-6),new Vector2(-11,6),new Vector2(11,6),new Vector2(10,-6)};
            for(int i=0;i<4;i++)
            {
                GameObject old = FindNamed("Square ("+(i+2)+")");
                if(old != null && old.transform.parent == null && old.GetComponent<Collider2D>() != null)
                {
                    Undo.SetTransformParent(old.transform, vehicles, "Reuse original cover");
                    Resize(old, oldPositions[i], new Vector2(2.5f,1.1f));
                }
            }
            foreach(string n in new[]{"Square", "Square (1)"})
            {
                GameObject old = FindNamed(n);
                if(old != null && old.transform.parent == null && old.GetComponent<Collider2D>() == null &&
                    old.GetComponent<SpriteRenderer>() != null && old.transform.localScale.magnitude >= 13f)
                {
                    Undo.RecordObject(old, "Disable old guide sprite"); old.SetActive(false);
                }
            }

            Undo.RecordObject(player.transform, "Player spawn");
            player.transform.position = new Vector3(0,-10,0);
            RecordPrefab(player.transform);
            Undo.RecordObject(playerShot, "Level 4 ammo override");
            playerShot.ammo = Mathf.Max(playerShot.ammo,70);
            RecordPrefab(playerShot);

            GameObject bounds = NewObject("MapBounds");
            bounds.layer = LayerMask.NameToLayer("Ignore Raycast");
            var box = Undo.AddComponent<BoxCollider2D>(bounds);
            box.isTrigger = true; box.size = new Vector2(42,26);
            CameraFollow follow = followers.Length == 1 ? followers[0] : Undo.AddComponent<CameraFollow>(cam.gameObject);
            Undo.RecordObject(follow,"Camera bounds");
            follow.enabled = true; follow.target = player.transform; follow.mapBounds = box;
            RecordPrefab(follow);
            Undo.RecordObject(cam,"Camera size"); cam.orthographicSize = 8f;
            Undo.RecordObject(cam.transform, "Camera starting position");
            cam.transform.position = new Vector3(0,-5,cam.transform.position.z);

            // Step 30: spawn locations, including extra points for large-map coverage.
            Transform points = NewObject("EnemySpawnPoints").transform;
            Vector2[] coords = { new Vector2(-7,-7),new Vector2(7,-7),new Vector2(-13,-2),new Vector2(13,-2),
                new Vector2(-13,3.5f),new Vector2(13,3.5f),new Vector2(-7,9),new Vector2(7,9),
                new Vector2(-18,-11),new Vector2(18,-11),new Vector2(-18,11),new Vector2(18,11),
                new Vector2(-4,-1),new Vector2(4,-1),new Vector2(-3,7),new Vector2(3,7)};
            Transform[] spawnPoints = new Transform[coords.Length];
            for(int i=0;i<coords.Length;i++)
            {
                Transform t = NewObject("Spawn"+(i+1).ToString("00"),points).transform;
                t.position=coords[i]; spawnPoints[i]=t;
            }
            Transform scoutPoint = NewObject("ScoutSpawn").transform;
            scoutPoint.position = new Vector3(0,4,0);

            // Preserve existing pickups; add named local instances for new map.
            Transform supplies = NewObject("Level4Supplies",expansion).transform;
            PlacePrefab(ammo, "Ammo_West",supplies,new Vector2(-13,-10));
            PlacePrefab(ammo, "Ammo_East",supplies,new Vector2(13,-10));
            PlacePrefab(ammo, "Ammo_North",supplies,new Vector2(4,10));
            PlacePrefab(health, "Health_West",supplies,new Vector2(-18,0));
            PlacePrefab(health, "Health_East",supplies,new Vector2(18,0));

            // Step 31: create scout asset using only existing placeholder sprites.
            GameObject temp = new GameObject("ScoutDrone");
            try
            {
                temp.layer = enemyLayer; temp.tag = "Enemy";
                var sprite = temp.AddComponent<SpriteRenderer>();
                sprite.sprite = disk; sprite.sortingLayerName = "Characters"; sprite.color = new Color(.95f,.72f,.15f);
                var collider = temp.AddComponent<CircleCollider2D>();
                collider.radius=.48f; collider.isTrigger=false;
                var hp = temp.AddComponent<Health>(); hp.maxHealth=2; hp.invincibleSeconds=.15f;
                var unit = temp.AddComponent<Level4Scout>();
                var light = new GameObject("ScannerLight"); light.transform.SetParent(temp.transform,false);
                light.transform.localScale = Vector3.one*.38f;
                var lightSprite = light.AddComponent<SpriteRenderer>(); lightSprite.sprite=disk; lightSprite.sortingLayerName="Characters"; lightSprite.sortingOrder=1;
                var area = new GameObject("DetectionArea"); area.transform.SetParent(temp.transform,false);
                var areaSprite = area.AddComponent<SpriteRenderer>(); areaSprite.sprite=disk; areaSprite.sortingLayerName="Ground"; areaSprite.sortingOrder=20;
                areaSprite.color = new Color(1f,.85f,.2f,.15f);
                var unitSO = new SerializedObject(unit);
                unitSO.FindProperty("scannerLight").objectReferenceValue = lightSprite;
                unitSO.FindProperty("detectionArea").objectReferenceValue = areaSprite;
                unitSO.ApplyModifiedPropertiesWithoutUndo();
                var saved = PrefabUtility.SaveAsPrefabAsset(temp,ScoutPath);
                if(saved == null) throw new InvalidOperationException("Could not create scout prefab.");
                scoutCreated = true;
            }
            finally { UnityEngine.Object.DestroyImmediate(temp); }

            // Step 32: mission HUD (non-interactive, below end-game canvas).
            GameObject mission = NewRect("MissionCanvas",null);
            Canvas missionCanvas = Undo.AddComponent<Canvas>(mission);
            missionCanvas.renderMode = RenderMode.ScreenSpaceOverlay; missionCanvas.sortingOrder=15;
            CanvasScaler scaler=Undo.AddComponent<CanvasScaler>(mission);
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            GameObject panel = NewRect("ObjectivePanel",mission.transform);
            RectTransform panelRect=panel.GetComponent<RectTransform>();
            panelRect.anchorMin=new Vector2(.5f,0); panelRect.anchorMax=new Vector2(.5f,0);
            panelRect.pivot=new Vector2(.5f,0); panelRect.anchoredPosition=new Vector2(0,24);
            panelRect.sizeDelta=new Vector2(840,94);
            var image=Undo.AddComponent<Image>(panel); image.color=new Color(.04f,.08f,.12f,.85f); image.raycastTarget=false;
            GameObject target = NewRect("ObjectiveText",panel.transform);
            RectTransform txtRect=target.GetComponent<RectTransform>(); txtRect.anchorMin=Vector2.zero; txtRect.anchorMax=Vector2.one;
            txtRect.offsetMin=new Vector2(16,8); txtRect.offsetMax=new Vector2(-16,-8);
            var objective = Undo.AddComponent<TextMeshProUGUI>(target);
            objective.font=font; objective.fontSize=28; objective.enableAutoSizing=true; objective.fontSizeMin=18; objective.fontSizeMax=28;
            objective.alignment=TextAlignmentOptions.Center; objective.color=Color.white; objective.raycastTarget=false;
            objective.text="CLEAR THE DISTRICT  |  0/10";

            // Step 33-34: reuse and configure original boss and screen components.
            Undo.RecordObject(boss.transform,"Boss location"); boss.transform.position=new Vector3(0,9.5f,0);
            Undo.RecordObject(boss,"Boss references");
            var bso = new SerializedObject(boss);
            bso.FindProperty("playerHealth").objectReferenceValue=player;
            bso.FindProperty("playerLayer").intValue=LayerMask.GetMask("Player");
            bso.FindProperty("circleWarning").objectReferenceValue=circle.GetComponent<Level4WarningMarker>();
            bso.FindProperty("beamWarning").objectReferenceValue=beam.GetComponent<Level4WarningMarker>();
            bso.FindProperty("arenaCenter").vector2Value=Vector2.zero;
            bso.FindProperty("arenaSize").vector2Value=new Vector2(42,26);
            if (bso.FindProperty("bossCore").objectReferenceValue == null)
            {
                GameObject core=NewObject("BossCore",boss.transform);
                core.transform.localScale=new Vector3(.38f,.38f,1);
                var coreSprite=Undo.AddComponent<SpriteRenderer>(core); coreSprite.sprite=disk; coreSprite.color=Color.cyan;
                coreSprite.sortingLayerName="Characters"; coreSprite.sortingOrder=5;
                bso.FindProperty("bossCore").objectReferenceValue=coreSprite;
            }
            bso.ApplyModifiedProperties();
            boss.enabled=true; RecordPrefab(boss);
            Undo.RecordObject(bossHud,"Boss HUD"); bossHud.enabled=true;
            SerializedObject hso = new SerializedObject(bossHud);
            hso.FindProperty("boss").objectReferenceValue=boss;
            hso.ApplyModifiedProperties();
            Undo.RecordObject(boss.gameObject,"Boss inactive"); boss.gameObject.SetActive(false);
            Undo.RecordObject(bossHud.gameObject,"Boss HUD inactive"); bossHud.gameObject.SetActive(false);

            foreach(Level4WarningMarker marker in InScene<Level4WarningMarker>())
                if(marker.transform.parent==null && (marker.name=="CircleWarning" || marker.name=="BeamWarning"))
                { Undo.RecordObject(marker.gameObject,"Disable old warning test instance"); marker.gameObject.SetActive(false); }

            if(gameScreens.Length==0)
            {
                // In the checked branch GameScreens is only an empty object; use existing shared prefab.
                var oldEvents=InScene<EventSystem>();
                GameObject placeholder = FindNamed("GameScreens");
                if (placeholder != null && placeholder.transform.childCount == 0 && placeholder.GetComponents<Component>().Length == 1)
                { Undo.RecordObject(placeholder,"Rename empty screens placeholder"); placeholder.name="GameScreens_Empty"; }
                GameObject screenInstance=(GameObject)PrefabUtility.InstantiatePrefab(screens,scene);
                Undo.RegisterCreatedObjectUndo(screenInstance,"Add shared game screens instance");
                if(screenInstance.GetComponentInChildren<EventSystem>(true)!=null)
                    foreach(EventSystem es in oldEvents)
                        if(es.gameObject.activeSelf){Undo.RecordObject(es.gameObject,"Disable duplicate EventSystem");es.gameObject.SetActive(false);}
            }
            GameObject directorGO=NewObject("Level4EncounterManager");
            var director=Undo.AddComponent<Level4EncounterDirector>(directorGO);
            director.playerHealth=player; director.bossObject=boss.gameObject; director.bossCanvas=bossHud.gameObject;
            director.objectiveText=objective; director.chaserPrefab=chaser.GetComponent<Health>(); director.fastEnemyPrefab=fast.GetComponent<Health>();
            director.enemySpawnPoints=spawnPoints; director.scoutSpawnPoint=scoutPoint;
            director.scoutPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(ScoutPath).GetComponent<Level4Scout>();
            director.wallLayer=LayerMask.GetMask("Wall");
            director.requiredKills=10;

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject=directorGO;
            Debug.Log("Level4 steps 29-35 configured. Review the scene, test in Play mode, then Ctrl+S. Scene backup: "+backup);
            EditorUtility.DisplayDialog("Level 4 setup complete",
              "Scene configured, NOT saved yet. Inspect the map and manager, then Ctrl+S. Test with Required Kills=2; restore 10 before committing.\nBackup: "+backup,"OK");
        }
        catch(Exception ex)
        {
            Undo.RevertAllDownToGroup(undoGroup);
            if(scoutCreated) AssetDatabase.DeleteAsset(ScoutPath);
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("Level 4 setup stopped",
                "Setup rolled back. Original saved scene backup: "+backup+"\n"+ex.Message,"OK");
        }
    }

    private static T[] InScene<T>() where T:Component =>
        scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();

    private static T SingleOrDefaultSafe<T>(this T[] values) where T:class => values.Length==1?values[0]:null;

    private static GameObject FindNamed(string name)
    {
        var matches=InScene<Transform>().Where(t=>t.name==name).ToArray();
        return matches.Length==1?matches[0].gameObject:null;
    }

    private static GameObject NewObject(string name, Transform parent=null)
    {
        var go=new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go,"Create "+name);
        if(parent!=null) go.transform.SetParent(parent,false);
        return go;
    }

    private static GameObject NewRect(string name, Transform parent)
    {
        var go=new GameObject(name,typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go,"Create "+name);
        go.layer=LayerMask.NameToLayer("UI");
        if(parent!=null) go.transform.SetParent(parent,false);
        return go;
    }

    private static void RecordPrefab(UnityEngine.Object obj)
    {
        if(PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        EditorUtility.SetDirty(obj);
    }

    private static void Resize(GameObject go, Vector2 pos,Vector2 size)
    {
        Undo.RecordObject(go.transform,"Resize "+go.name);
        go.transform.position=new Vector3(pos.x,pos.y,0);
        go.transform.localScale=new Vector3(size.x,size.y,1);
        RecordPrefab(go.transform);
    }

    private static void SetColor(SpriteRenderer sr,Color c)
    {
        Undo.RecordObject(sr,"Set whitebox color"); sr.color=c; RecordPrefab(sr);
    }

    private static void Block(string name,Transform parent,Sprite sprite,Vector2 pos,Vector2 size,Color color,bool solid)
    {
        GameObject go=NewObject(name,parent); Resize(go,pos,size);
        var sr=Undo.AddComponent<SpriteRenderer>(go); sr.sprite=sprite; sr.color=color;
        sr.sortingLayerName=solid?"Objects":"Ground"; sr.sortingOrder=name=="NorthernPlaza"?1:(name.StartsWith("Lane_")?2:0);
        if(solid){go.layer=LayerMask.NameToLayer("Wall"); var col=Undo.AddComponent<BoxCollider2D>(go); col.size=Vector2.one;}
    }

    private static void PlacePrefab(GameObject prefab,string name,Transform parent,Vector2 position)
    {
        GameObject go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
        Undo.RegisterCreatedObjectUndo(go,"Add "+name); go.name=name; go.transform.SetParent(parent,false);
        go.transform.position=position; RecordPrefab(go.transform); RecordPrefab(go);
    }
}
#endif
