#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only runs when explicitly selected in Edit Mode. Applies Kenney environment and unit art without replacing the boss.
public static class Level4LibraryPolish
{
    private const string ScenePath = "Assets/Scenes/Level4.unity";
    private const string ArtPath = "Assets/Art/Level4/Kenney";
    private const string PrefabPath = "Assets/Prefabs/Level4";
    private const string VisualName = "KenneyVisual";
    private const string DecorName = "Level4_Kenney_Decoration";
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private static readonly Color GroundTint = new Color(.34f,.73f,1f);
    private static readonly Color RoadTint = new Color(.46f,.51f,.56f);
    private static readonly Color PlazaTint = new Color(.60f,.66f,.70f);
    private static readonly Color BuildingTint = new Color(.76f,.82f,.87f);
    private static readonly Color VehicleTint = new Color(.67f,.72f,.74f);

    [MenuItem("Tools/Mechanical Awakening/Level 4/Apply Licensed Art and Audio")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Level 4", "Stop Play Mode before applying assets.", "OK"); return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Level 4", "Open Assets/Scenes/Level4.unity first. No changes made.", "OK"); return;
        }
        if (scene.isDirty)
        {
            EditorUtility.DisplayDialog("Level 4", "Save the scene with Ctrl+S first, then run this command again.", "OK"); return;
        }
        var all = All(scene);
        var director = Array.Find(all, t => t.GetComponent<Level4EncounterDirector>() != null)?.GetComponent<Level4EncounterDirector>();
        if (director == null || director.bossObject == null || director.scoutPrefab == null ||
            director.chaserPrefab == null || director.fastEnemyPrefab == null ||
            Find(all,"Ground_Base") == null || Find(all,"CentralAvenue") == null ||
            Find(all,"CrossStreet") == null || Find(all,"NorthernPlaza") == null)
        {
            EditorUtility.DisplayDialog("Level 4", "Expected enhanced Level4 scene not found. No scene edits made.", "OK"); return;
        }
        // Avoid proceeding with a different layout: the decoration positions are for the current 42x26 arena.
        var ground = Find(all,"Ground_Base");
        if (Mathf.Abs(ground.lossyScale.x - 42f) > .5f || Mathf.Abs(ground.lossyScale.y - 26f) > .5f)
        {
            EditorUtility.DisplayDialog("Level 4", "Arena size differs from the expected 42 x 26 layout. No scene edits made.", "OK"); return;
        }
        if (!EditorUtility.DisplayDialog("Apply Level 4 licensed assets?",
            "This changes only Level4.unity, Level4 prefabs and the imported CC0 folder. Existing gameplay scripts, transforms, collision shapes, layers and spawn points are preserved. It is designed to be rerunnable. Make sure your current work is committed or backed up.", "Apply", "Cancel")) return;
        try
        {
            ImportSprites();
            // Validate asset loading before touching scene/prefab content.
            foreach (var key in new[]{"scifiTile_41","road_asphalt01","road_asphalt02","road_asphalt22",
                "road_asphalt70","road_asphalt90","scifiStructure_04","scifiStructure_07","scifiStructure_08",
                "scifiStructure_09","scifiStructure_10","scifiStructure_11","scifiStructure_12","scifiStructure_16",
                "tank_dark","tank_red","tank_blue","crateMetal","barrelRust_top","barrelBlack_top",
                "fenceYellow","oilSpill_large","oilSpill_small","barricadeMetal","car_black_1","car_blue_1",
                "car_green_3","car_red_3","car_yellow_1","cone_straight","barrier_red","circle_03"}) GetSprite(key);
            string[] cues = {"warning","impact","alarm","scan","phase","victory","hurt","spawn","shot","pickup"};
            foreach (string cue in cues)
                if (Resources.Load<AudioClip>("Level4Sounds/" + cue) == null)
                    throw new InvalidOperationException("Missing audio asset: " + cue);

            Undo.IncrementCurrentGroup();
            int undo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Level4 licensed city polish");

            Surface(ground, "scifiTile_41", 2.8f, GroundTint);
            Surface(Find(all,"CentralAvenue"), "road_asphalt01", 6f, RoadTint, 0);
            Surface(Find(all,"CrossStreet"), "road_asphalt02", 4f, RoadTint, 1);
            Surface(Find(all,"NorthernPlaza"), "road_asphalt22", 3f, PlazaTint, 3);

            int changed=0;
            foreach (Transform t in all)
            {
                if (t.name.StartsWith("Building_"))
                {
                    string key = t.name.EndsWith("North") ? (t.name.Contains("-1") ? "scifiStructure_04" : "scifiStructure_07") :
                        t.name.EndsWith("South") ? (t.name.Contains("-1") ? "scifiStructure_08" : "scifiStructure_10") : "scifiStructure_09";
                    StaticVisual(t,key,BuildingTint); changed++;
                }
                else if (t.name.StartsWith("Car_"))
                {
                    string key = t.name.EndsWith("_A") ? "car_blue_1" :
                        t.name.EndsWith("_B") ? "car_black_1" : "car_green_3";
                    StaticVisual(t,key,VehicleTint,t.localScale.x > t.localScale.y ? 90f : 0f); changed++;
                }
                else if (t.name.StartsWith("Crate_"))
                {
                    StaticVisual(t,"crateMetal",new Color(.80f,.86f,.88f)); changed++;
                }
                else if (t.name.StartsWith("Square (") && t.parent != null && t.parent.name == "Vehicles")
                {
                    StaticVisual(t,t.name.EndsWith("(2)") || t.name.EndsWith("(4)") ? "car_red_3" : "car_yellow_1",
                        VehicleTint,90f); changed++;
                }
                else if ((t.name == "Square" || t.name == "Square (1)") && t.GetComponent<SpriteRenderer>() != null && t.GetComponent<Collider2D>() == null)
                {
                    // Old crossing placeholders would overlap the new asphalt, so remove them visually only.
                    var sr = t.GetComponent<SpriteRenderer>(); Undo.RecordObject(sr,"Hide obsolete road art"); sr.enabled=false;
                }
                else if (t.name.StartsWith("Lane_"))
                {
                    var sr=t.GetComponent<SpriteRenderer>();
                    if (sr != null) { Undo.RecordObject(sr,"Road markings"); sr.color = new Color(.87f,.79f,.53f,.90f); sr.sortingOrder = 5; }
                }
                else if (t.name.StartsWith("Boundary_"))
                {
                    var sr=t.GetComponent<SpriteRenderer>(); if (sr != null)
                    { Undo.RecordObject(sr,"Boundary"); sr.color=new Color(.19f,.25f,.27f); }
                }
            }
            Decorate(scene, all);

            // Preserve the dedicated guardian sprite and chest core configured in Level4.unity.
            var boss = director.bossObject.GetComponent<Level4BossController>();
            if (boss != null)
            {
                // Feedback owns audio playback and respects the Level4 volume and pause settings.
                var settings = new SerializedObject(boss);
                foreach (string field in new[]{"warningSound","impactSound","phaseChangeSound"})
                {
                    var prop = settings.FindProperty(field);
                    if (prop != null) prop.objectReferenceValue = null;
                }
                settings.ApplyModifiedProperties();
            }
            EditScout();
            Health chaser = Variant(scene, "Assets/Prefabs/Units/Enemy_Chaser.prefab",
                "Enemy_Chaser_L4_Kenney.prefab","tank_dark",new Color(.91f,.86f,.76f));
            Health fast = Variant(scene, "Assets/Prefabs/Units/Enemy_Fast.prefab",
                "Enemy_Fast_L4_Kenney.prefab","tank_red",new Color(.91f,.91f,.91f));
            Undo.RecordObject(director,"Level4-only enemy assets");
            director.chaserPrefab = chaser;
            director.fastEnemyPrefab = fast;
            director.enableGeneratedAudio = true;
            director.cueVolume = .42f;
            EditorUtility.SetDirty(director);
            Undo.CollapseUndoOperations(undo);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Scene could not be saved.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Level4: Licensed artwork applied to {changed} existing obstacles; scene-only decorations and enemy variants saved. Test the entire level before committing.");
            EditorUtility.DisplayDialog("Level 4 art and audio applied",
                "Scene saved. Play Level 4 and test clearing, scout detection, boss phases, pickups, death and victory. Inspect Console for errors. No Git operation was performed.", "OK");
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("Level4 import incomplete", "Some steps may have applied. Read Console before saving or rerunning. " + ex.Message, "OK");
        }
    }

    private static Transform[] All(Scene scene)
    {
        var items = new List<Transform>();
        foreach (var root in scene.GetRootGameObjects()) items.AddRange(root.GetComponentsInChildren<Transform>(true));
        return items.ToArray();
    }
    private static Transform Find(Transform[] all,string name) => Array.Find(all,t=>t != null && t.name == name);

    private static void ImportSprites()
    {
        sprites.Clear();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{ArtPath}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png",StringComparison.OrdinalIgnoreCase)) continue;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.GetSourceTextureWidthAndHeight(out int w,out int h);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Mathf.Max(w,h);
            importer.spritePivot = new Vector2(.5f,.5f);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var ts = new TextureImporterSettings();
            importer.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(ts);
            importer.SaveAndReimport();
        }
    }

    private static Sprite GetSprite(string key)
    {
        if (sprites.TryGetValue(key,out Sprite cached) && cached != null) return cached;
        string path = key == "circle_03" ? ArtPath+"/Resources/Level4Visuals/"+key+".png" : ArtPath+"/"+key+".png";
        Sprite result=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (result == null) throw new InvalidOperationException("Missing imported sprite: " + path);
        sprites[key]=result;
        return result;
    }
    private static SpriteRenderer Visual(Transform parent, SpriteRenderer source)
    {
        Transform child=parent.Find(VisualName);
        if (child == null)
        {
            var go = new GameObject(VisualName);
            Undo.RegisterCreatedObjectUndo(go,"Create Level4 visual");
            go.transform.SetParent(parent,false);
            child=go.transform;
            go.AddComponent<SpriteRenderer>();
        }
        SpriteRenderer sr=child.GetComponent<SpriteRenderer>();
        Undo.RecordObjects(new UnityEngine.Object[]{source,sr,child},"Set Level4 art");
        child.localPosition=Vector3.zero;
        sr.sortingLayerID=source.sortingLayerID; sr.sortingOrder=source.sortingOrder;
        sr.sharedMaterial=source.sharedMaterial;
        sr.enabled=true; source.enabled=false;
        return sr;
    }
    private static void StaticVisual(Transform t,string key,Color color,float angle=0f)
    {
        var original=t.GetComponent<SpriteRenderer>(); if(original==null) return;
        var sr=Visual(t,original);
        sr.sprite=GetSprite(key); sr.color=color; sr.drawMode=SpriteDrawMode.Simple;
        var child=sr.transform;
        child.localRotation=Quaternion.Euler(0,0,angle);
        Vector2 s=sr.sprite.bounds.size;
        // Original whitebox root transform and collider are unchanged.
        child.localScale=new Vector3(1f/Mathf.Max(.001f,s.x),1f/Mathf.Max(.001f,s.y),1f);
    }
    private static void Surface(Transform t,string key,float tileWorld,Color tint,int? order=null)
    {
        var source=t.GetComponent<SpriteRenderer>(); if(source==null) throw new InvalidOperationException("Missing renderer: "+t.name);
        var sr=Visual(t,source); sr.sprite=GetSprite(key); sr.color=tint;
        Vector2 sz=source.sprite!=null ? (Vector2)source.sprite.bounds.size : Vector2.one;
        float wx=Mathf.Abs(t.lossyScale.x),wy=Mathf.Abs(t.lossyScale.y);
        sr.transform.localRotation=Quaternion.identity;
        Vector2 sp=sr.sprite.bounds.size;
        sr.transform.localScale=new Vector3(tileWorld/(wx*sp.x),tileWorld/(wy*sp.y),1);
        sr.drawMode=SpriteDrawMode.Tiled; sr.tileMode=SpriteTileMode.Continuous;
        sr.size=new Vector2(wx*sz.x/tileWorld*sp.x,wy*sz.y/tileWorld*sp.y);
        if(order.HasValue) sr.sortingOrder=order.Value;
    }

    private static void Decorate(Scene scene,Transform[] all)
    {
        Transform old=Find(all,DecorName); if(old!=null) Undo.DestroyObjectImmediate(old.gameObject);
        var root=new GameObject(DecorName);
        SceneManager.MoveGameObjectToScene(root,scene);
        Undo.RegisterCreatedObjectUndo(root,"Level4 licensed decals");
        int groundLayer=Find(all,"NorthernPlaza").GetComponent<SpriteRenderer>().sortingLayerID;
        int objectsLayer=Find(all,"Boundary_Top").GetComponent<SpriteRenderer>().sortingLayerID;
        // The crossing patch removes the curb at the junction.
        Decal(root.transform,"Intersection","road_asphalt22",new Vector2(0,0),new Vector2(6,4),RoadTint,groundLayer,2);
        Decal(root.transform,"Plaza checkpoint","road_asphalt70",new Vector2(0,5.85f),new Vector2(5,1.25f),PlazaTint,groundLayer,4);
        Decal(root.transform,"Landing marker west","road_asphalt90",new Vector2(-3.3f,9.5f),new Vector2(2.0f,2.0f),PlazaTint,groundLayer,4);
        Decal(root.transform,"Landing marker east","road_asphalt90",new Vector2(3.3f,9.5f),new Vector2(2.0f,2.0f),PlazaTint,groundLayer,4);
        for(int side=-1;side<=1;side+=2)
        {
            // Oil marks are walkable, not new invisible collision obstacles.
            Decal(root.transform,"Oil north "+side,"oilSpill_large",new Vector2(side*11.4f,4.8f),new Vector2(2.4f,2.1f),new Color(.67f,.70f,.73f,.78f),groundLayer,6,side*25f);
            Decal(root.transform,"Oil south "+side,"oilSpill_small",new Vector2(side*9.6f,-4.7f),new Vector2(1.6f,1.4f),new Color(.65f,.68f,.70f,.74f),groundLayer,6);
            // These flush building-roof components lie within existing obstacle footprints.
            Decal(root.transform,"Roof cooling unit "+side,"scifiStructure_11",new Vector2(side*16.9f,7.9f),new Vector2(1.2f,1.2f),Color.white,objectsLayer,2);
            Decal(root.transform,"Roof antenna "+side,"scifiStructure_12",new Vector2(side*15.2f,-7.1f),new Vector2(1.55f,1.55f),Color.white,objectsLayer,2);
            Decal(root.transform,"Roof power module "+side,"scifiStructure_16",new Vector2(side*8.5f,11.45f),new Vector2(.9f,.9f),Color.white,objectsLayer,2);
            for(int x=-18;x<=18;x+=3)
                Decal(root.transform,"Perimeter rail "+side+" "+x,"fenceYellow",new Vector2(x,side*12.85f),new Vector2(2.65f,.44f),new Color(.83f,.86f,.87f),objectsLayer,1);
            // Mark barrels on the existing crate obstacle, not separate blocking geometry.
            Decal(root.transform,"Crate details "+side,"barrelRust_top",new Vector2(side*5f,-10f),new Vector2(.42f,.42f),Color.white,objectsLayer,2);
        }
    }
    private static void Decal(Transform parent,string name,string key,Vector2 pos,Vector2 size,Color color,int layer,int order,float angle=0f)
    {
        var go=new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go,"Place licensed decoration");
        go.transform.SetParent(parent,false);
        go.transform.localPosition=new Vector3(pos.x,pos.y,0);
        go.transform.localRotation=Quaternion.Euler(0,0,angle);
        var sr=go.AddComponent<SpriteRenderer>();sr.sprite=GetSprite(key);
        Vector2 sp=sr.sprite.bounds.size;
        go.transform.localScale=new Vector3(size.x/sp.x,size.y/sp.y,1);
        sr.color=color;sr.sortingLayerID=layer;sr.sortingOrder=order;
    }

    private static void Body(GameObject go,string key,Color tint)
    {
        var sr=go.GetComponent<SpriteRenderer>();
        if(sr == null) throw new InvalidOperationException("Missing body renderer on "+go.name);
        Undo.RecordObject(sr,"Level4 body art");
        sr.sprite=GetSprite(key);sr.drawMode=SpriteDrawMode.Simple;sr.color=tint;sr.enabled=true;
        EditorUtility.SetDirty(sr);
        if (PrefabUtility.IsPartOfPrefabInstance(sr)) PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
    }
    private static void EditScout()
    {
        string path=PrefabPath+"/ScoutDrone.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path)==null) throw new IOException("ScoutDrone prefab missing");
        GameObject root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            Body(root,"tank_blue",new Color(.93f,.92f,.84f));
            // The existing Scout light and large detection area remain available to Level4Scout.
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    private static Health Variant(Scene scene,string sourcePath,string fileName,string key,Color tint)
    {
        string path=PrefabPath+"/"+fileName;
        GameObject existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            GameObject contents=PrefabUtility.LoadPrefabContents(path);
            try { Body(contents,key,tint); PrefabUtility.SaveAsPrefabAsset(contents,path); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        else
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if(source==null) throw new IOException("Shared source prefab missing: "+sourcePath);
            GameObject instance=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);
            try
            {
                Body(instance,key,tint);
                GameObject saved=PrefabUtility.SaveAsPrefabAsset(instance,path);
                if(saved==null) throw new IOException("Could not save variant: "+path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prefab == null || prefab.GetComponent<Health>()==null) throw new IOException("Variant missing Health: "+path);
        return prefab.GetComponent<Health>();
    }
}
#endif
