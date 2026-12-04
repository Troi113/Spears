using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor tool that (re)generates the materials, prefabs and scenes for the game.
/// Menu: Spears > Build Everything. Safe to run again - assets are updated in place,
/// but any hand edits to the generated prefabs and scenes are overwritten.
/// </summary>
public static partial class SpearsGameBuilder
{
    const string MatDir = "Assets/Materials";
    const string PrefabDir = "Assets/Prefabs";
    const string FxDir = "Assets/Prefabs/FX";
    const string SceneDir = "Assets/Scenes";
    const string AudioDir = "Assets/Audio";
    const string TmpEssentials = "Assets/TextMesh Pro";

    static readonly string[] GameTags = { "Ground", "Platform", "Hazard", "Spear", "Crate", "Gem", "Heart", "Checkpoint", "Goal", "FallZone" };

    // Materials
    static Material mGround, mGroundAlt, mWall, mPlayer, mPlayerAccent, mHazard, mMetal, mCrate, mCrateDark, mGem, mHeart,
        mTargetRed, mTargetWhite, mTargetActive, mGate, mFlagOff, mFlagOn, mGoal, mLava, mPlatform, mBoulder,
        mDarkWood, mLightWood, mSteel, mLightSteel, mParticle, mReticle, mStripe;

    // Prefabs
    static GameObject pFloor, pWall, pSpearModel, pSpear, pPlayer, pGem, pHeart, pTarget, pMovingTarget, pGate, pCrate,
        pSpinner, pPendulum, pSpikeTrap, pPlatform, pCrusher, pBoulder, pBoulderSpawner, pCheckpoint, pGoal,
        pMainManager, pCanvas;

    static GameObject fxHit, fxCollect, fxDamage, fxBreak, fxWin, fxHeal;

    static Mesh cubeMesh;

    [MenuItem("Spears/Build Everything (Materials, Prefabs, Scenes)")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Spears", "Stop Play mode first.", "OK");
            return;
        }

        // The UI uses TextMeshPro, which needs its essential resources imported once.
        if (!AssetDatabase.IsValidFolder(TmpEssentials))
        {
            AssetDatabase.ImportPackage("Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage", false);
            Debug.Log("[Spears] Imported TMP Essential Resources. Run Spears > Build Everything again.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();
        foreach (string dir in new[] { MatDir, PrefabDir, FxDir, SceneDir })
            EnsureFolder(dir);
        EnsureTags();
        bool restartNeeded = EnsureLegacyInputEnabled();

        cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        BuildMaterials();
        BuildFx();
        BuildPrefabs();
        BuildCanvasPrefab();
        AssetDatabase.DeleteAsset(PrefabDir + "/AudioManager.prefab");
        AssetDatabase.DeleteAsset(PrefabDir + "/GameUI.prefab");
        AssetDatabase.SaveAssets();

        BuildMenuScene();
        BuildLevel1();
        BuildLevel2();
        BuildLevel3();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SceneDir + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(SceneDir + "/Level1.unity", true),
            new EditorBuildSettingsScene(SceneDir + "/Level2.unity", true),
            new EditorBuildSettingsScene(SceneDir + "/Level3.unity", true),
        };
        PlayerSettings.productName = "Spears";
        AssetDatabase.SaveAssets();

        EditorSceneManager.OpenScene(SceneDir + "/MainMenu.unity");
        SpearsPlayFromMenu.Apply();
        Debug.Log("[Spears] Build complete: materials, prefabs, MainMenu + 3 level scenes."
            + (restartNeeded ? " RESTART NEEDED: Active Input Handling was changed to Both (Spears > Restart Editor)." : ""));
    }

    [MenuItem("Spears/Restart Editor")]
    public static void RestartEditor()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());
    }

    [MenuItem("Spears/Build Windows Player")]
    public static void BuildWindows()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            EditorUtility.DisplayDialog("Spears",
                "Windows Build Support is not installed for this Unity version.\n\n" +
                "Unity Hub > Installs > (this version) > Add modules > Windows Build Support (Mono).", "OK");
            return;
        }
        var options = new BuildPlayerOptions
        {
            scenes = new[] { SceneDir + "/MainMenu.unity", SceneDir + "/Level1.unity", SceneDir + "/Level2.unity", SceneDir + "/Level3.unity" },
            locationPathName = "Builds/Windows/Spears.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[Spears] Windows build: " + report.summary.result + " -> " + options.locationPathName);
        if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorUtility.RevealInFinder(options.locationPathName);
    }

    // =====================================================================
    //  Project setup
    // =====================================================================

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }

    /// <summary>Adds the tags the scripts check with CompareTag.</summary>
    static void EnsureTags()
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        foreach (string tag in GameTags)
        {
            bool exists = false;
            for (int i = 0; i < tags.arraySize; i++)
                if (tags.GetArrayElementAtIndex(i).stringValue == tag) exists = true;
            if (exists) continue;
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// The scripts use the classic Input class (Input.GetAxis, Input.GetKeyDown), so Active Input
    /// Handling must be "Both". Returns true if it had to be changed (the editor must restart).
    /// </summary>
    static bool EnsureLegacyInputEnabled()
    {
        SerializedObject settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        SerializedProperty handler = settings.FindProperty("activeInputHandler");
        if (handler == null || handler.intValue == 2) return false;
        handler.intValue = 2;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        return true;
    }

    // =====================================================================
    //  Helpers
    // =====================================================================

    static Material Mat(string name, Color color, float smoothness = 0.3f, float metallic = 0f, Color? emission = null,
        string shader = "Universal Render Pipeline/Lit")
    {
        string path = $"{MatDir}/{name}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
        }
        m.shader = Shader.Find(shader);
        m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
        Material mat, bool keepCollider = false, Vector3? euler = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Empty(string name, Transform parent, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go;
    }

    /// <summary>Sets a serialized field by name (also records the change on prefab instances).</summary>
    static void Set(Object target, string field, object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogError($"[Spears] Field '{field}' not found on {target.GetType().Name}");
            return;
        }
        switch (value)
        {
            case null: p.objectReferenceValue = null; break;
            case int i: p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Vector3 v: p.vector3Value = v; break;
            case Color c: p.colorValue = c; break;
            case Object[] arr:
                p.arraySize = arr.Length;
                for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).objectReferenceValue = arr[k];
                break;
            case Object o: p.objectReferenceValue = o; break;
            default: Debug.LogError($"[Spears] Unsupported value for '{field}'"); break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject SavePrefab(GameObject go, string name, string dir = PrefabDir)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{name}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject Nest(GameObject prefab, Transform parent, Vector3 localPos, Vector3? euler = null, string name = null)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.localPosition = localPos;
        if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
        if (name != null) go.name = name;
        return go;
    }

    static AudioClip Clip(string name)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{name}.wav");
        if (clip == null) Debug.LogWarning($"[Spears] Missing audio clip {name}.wav");
        return clip;
    }

    /// <summary>Adds an AudioSource for one-shot sound effects.</summary>
    static AudioSource SfxSource(GameObject go)
    {
        AudioSource source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = 0.7f;
        return source;
    }

    static ParticleSystem Particles(GameObject fxPrefab)
    {
        return fxPrefab.GetComponent<ParticleSystem>();
    }

    // =====================================================================
    //  Materials
    // =====================================================================

    static void BuildMaterials()
    {
        mGround = Mat("Ground", new Color(0.36f, 0.42f, 0.38f), 0.1f);
        mGroundAlt = Mat("GroundAlt", new Color(0.30f, 0.34f, 0.40f), 0.1f);
        mWall = Mat("Wall", new Color(0.17f, 0.19f, 0.24f), 0.15f);
        mPlayer = Mat("Player", new Color(0.15f, 0.45f, 0.95f), 0.5f);
        mPlayerAccent = Mat("PlayerAccent", new Color(0.95f, 0.95f, 1f), 0.6f, 0f, new Color(0.5f, 0.7f, 1f) * 0.8f);
        mHazard = Mat("Hazard", new Color(0.85f, 0.12f, 0.12f), 0.4f, 0f, new Color(0.6f, 0.05f, 0.05f));
        mMetal = Mat("Metal", new Color(0.55f, 0.57f, 0.62f), 0.7f, 0.8f);
        mCrate = Mat("Crate", new Color(0.62f, 0.42f, 0.2f), 0.1f);
        mCrateDark = Mat("CrateDark", new Color(0.38f, 0.24f, 0.1f), 0.1f);
        mGem = Mat("Gem", new Color(0.1f, 0.9f, 0.95f), 0.9f, 0f, new Color(0.1f, 0.9f, 0.95f) * 1.5f);
        mHeart = Mat("Heart", new Color(1f, 0.3f, 0.5f), 0.8f, 0f, new Color(1f, 0.2f, 0.4f) * 1.5f);
        mTargetRed = Mat("TargetRed", new Color(0.9f, 0.15f, 0.15f), 0.3f);
        mTargetWhite = Mat("TargetWhite", new Color(0.95f, 0.95f, 0.95f), 0.3f);
        mTargetActive = Mat("TargetActive", new Color(0.2f, 0.9f, 0.3f), 0.3f, 0f, new Color(0.1f, 0.9f, 0.2f) * 1.5f);
        mGate = Mat("Gate", new Color(0.5f, 0.25f, 0.8f), 0.5f, 0.2f, new Color(0.3f, 0.1f, 0.6f) * 0.6f);
        mFlagOff = Mat("FlagInactive", new Color(0.8f, 0.3f, 0.2f), 0.2f);
        mFlagOn = Mat("FlagActive", new Color(0.2f, 0.9f, 0.3f), 0.2f, 0f, new Color(0.1f, 0.8f, 0.2f));
        mGoal = Mat("Goal", new Color(1f, 0.82f, 0.2f), 0.8f, 0.3f, new Color(1f, 0.75f, 0.1f) * 1.5f);
        mLava = Mat("Lava", new Color(0.55f, 0.12f, 0.03f), 0.5f, 0f, new Color(0.7f, 0.13f, 0f));
        mPlatform = Mat("Platform", new Color(0.15f, 0.7f, 0.65f), 0.4f);
        mBoulder = Mat("Boulder", new Color(0.4f, 0.33f, 0.3f), 0.05f);
        mStripe = Mat("Stripe", new Color(0.95f, 0.95f, 0.95f), 0.2f);
        mReticle = Mat("Reticle", new Color(1f, 1f, 1f), 0.2f, 0f, Color.white * 1.5f);
        // Spear model colours (from the original Quaternius material values, brightened a little for readability).
        mDarkWood = Mat("Spear_DarkWood", new Color(0.36f, 0.20f, 0.11f), 0.3f);
        mLightWood = Mat("Spear_LightWood", new Color(0.52f, 0.31f, 0.17f), 0.3f);
        mSteel = Mat("Spear_Steel", new Color(0.55f, 0.58f, 0.63f), 0.7f, 0.6f);
        mLightSteel = Mat("Spear_LightSteel", new Color(0.72f, 0.75f, 0.8f), 0.8f, 0.6f);
        mParticle = Mat("Particle", Color.white, 0f, 0f, null, "Universal Render Pipeline/Particles/Unlit");
    }

    // =====================================================================
    //  Particle effects
    // =====================================================================

    static void BuildFx()
    {
        fxHit = SavePrefab(MakeParticles("FX_Hit", new Color(1f, 0.9f, 0.3f), 18, 6f, 0.16f, 0.45f, 1f, 0.1f), "FX_Hit", FxDir);
        fxCollect = SavePrefab(MakeParticles("FX_Collect", new Color(0.2f, 0.95f, 1f), 16, 4f, 0.14f, 0.5f, -0.3f, 0.2f), "FX_Collect", FxDir);
        fxHeal = SavePrefab(MakeParticles("FX_Heal", new Color(1f, 0.35f, 0.55f), 16, 3.5f, 0.16f, 0.6f, -0.5f, 0.2f), "FX_Heal", FxDir);
        fxDamage = SavePrefab(MakeParticles("FX_Damage", new Color(1f, 0.15f, 0.1f), 22, 6f, 0.2f, 0.5f, 1.5f, 0.3f), "FX_Damage", FxDir);
        fxWin = SavePrefab(MakeParticles("FX_Win", new Color(1f, 0.85f, 0.2f), 80, 11f, 0.25f, 1.6f, 1f, 0.5f), "FX_Win", FxDir);

        // The break effect carries its own sound, because the crate or boulder that spawns it disappears.
        GameObject breakFx = MakeParticles("FX_Break", new Color(0.6f, 0.4f, 0.2f), 28, 7f, 0.35f, 0.7f, 2f, 0.6f);
        AudioSource breakAudio = breakFx.AddComponent<AudioSource>();
        breakAudio.clip = Clip("sfx_break");
        breakAudio.playOnAwake = true;
        breakAudio.volume = 0.7f;
        fxBreak = SavePrefab(breakFx, "FX_Break", FxDir);
    }

    static GameObject MakeParticles(string name, Color color, int count, float speed, float size, float lifetime,
        float gravity, float radius, bool loop = false, float rate = 0f)
    {
        GameObject go = new GameObject(name);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = loop ? 2f : 1f;
        main.loop = loop;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.5f));
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = true;
        main.maxParticles = 200;
        main.stopAction = loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = rate;
        if (!loop) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = cubeMesh;
        r.sharedMaterial = mParticle;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    // =====================================================================
    //  Gameplay prefabs
    // =====================================================================

    static void BuildPrefabs()
    {
        // ---- Building blocks ----
        GameObject floor = Prim(PrimitiveType.Cube, "FloorBlock", null, Vector3.zero, Vector3.one, mGround, true);
        floor.tag = "Ground";
        pFloor = SavePrefab(floor, "FloorBlock");
        pWall = SavePrefab(Prim(PrimitiveType.Cube, "WallBlock", null, Vector3.zero, Vector3.one, mWall, true), "WallBlock");

        // ---- Main Manager (score and health that persist between scenes) ----
        {
            GameObject root = new GameObject("Main Manager");
            root.AddComponent<MainManager>();
            pMainManager = SavePrefab(root, "Main Manager");
        }

        pSpearModel = BuildSpearModel();
        pSpear = BuildSpear();
        pPlayer = BuildPlayer();

        // ---- Gem (collected by the player through its tag) ----
        {
            GameObject root = new GameObject("Gem");
            root.tag = "Gem";
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 0.7f;
            GameObject visual = Prim(PrimitiveType.Cube, "Visual", root.transform, Vector3.zero, Vector3.one * 0.45f, mGem, false, new Vector3(45f, 0f, 45f));
            Set(visual.AddComponent<RotateObject>(), "rotationSpeed", 140f);
            pGem = SavePrefab(root, "Gem");
        }

        // ---- Heart pickup ----
        {
            GameObject root = new GameObject("Heart");
            root.tag = "Heart";
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.isTrigger = true; col.radius = 0.8f;
            GameObject visual = Empty("Visual", root.transform, Vector3.zero);
            Prim(PrimitiveType.Cube, "Vertical", visual.transform, Vector3.zero, new Vector3(0.25f, 0.8f, 0.25f), mHeart);
            Prim(PrimitiveType.Cube, "Horizontal", visual.transform, Vector3.zero, new Vector3(0.8f, 0.25f, 0.25f), mHeart);
            Set(visual.AddComponent<RotateObject>(), "rotationSpeed", 100f);
            pHeart = SavePrefab(root, "Heart");
            AssetDatabase.DeleteAsset(PrefabDir + "/HeartPickup.prefab");
        }

        pTarget = BuildTargetPrefab("Target", false);
        pMovingTarget = BuildTargetPrefab("MovingTarget", true);

        // ---- Gate ----
        {
            GameObject root = new GameObject("Gate");
            Gate gate = root.AddComponent<Gate>();
            SfxSource(root);
            Prim(PrimitiveType.Cube, "PostLeft", root.transform, new Vector3(-2.25f, 2.25f, 0f), new Vector3(0.5f, 4.5f, 0.9f), mWall, true);
            Prim(PrimitiveType.Cube, "PostRight", root.transform, new Vector3(2.25f, 2.25f, 0f), new Vector3(0.5f, 4.5f, 0.9f), mWall, true);
            GameObject door = Prim(PrimitiveType.Cube, "Door", root.transform, new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 0.5f), mGate, true);
            door.AddComponent<Rigidbody>().isKinematic = true;
            Set(gate, "door", door);
            Set(gate, "openSound", Clip("sfx_gate"));
            pGate = SavePrefab(root, "Gate");
        }

        // ---- Crate ----
        {
            GameObject root = new GameObject("Crate");
            root.tag = "Crate";
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1f, 0f); col.size = new Vector3(2f, 2f, 2f);
            Set(root.AddComponent<Crate>(), "explosionParticle", Particles(fxBreak));
            Prim(PrimitiveType.Cube, "Box", root.transform, new Vector3(0f, 1f, 0f), Vector3.one * 1.9f, mCrate);
            Prim(PrimitiveType.Cube, "FrameH", root.transform, new Vector3(0f, 1f, 0f), new Vector3(2f, 0.3f, 2f), mCrateDark);
            Prim(PrimitiveType.Cube, "FrameV", root.transform, new Vector3(0f, 1f, 0f), new Vector3(0.3f, 2f, 2f), mCrateDark);
            pCrate = SavePrefab(root, "Crate");
            AssetDatabase.DeleteAsset(PrefabDir + "/BreakableCrate.prefab");
        }

        // ---- Spinner (the whole object is tagged Hazard) ----
        {
            GameObject root = new GameObject("Spinner");
            root.tag = "Hazard";
            root.AddComponent<Rigidbody>().isKinematic = true;
            root.AddComponent<Spinner>();
            Prim(PrimitiveType.Cylinder, "Hub", root.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.5f, 0.9f), mMetal, true);
            Prim(PrimitiveType.Cube, "Arm", root.transform, new Vector3(0f, 0.7f, 0f), new Vector3(9f, 0.5f, 0.5f), mHazard, true);
            pSpinner = SavePrefab(root, "Spinner");
        }

        // ---- Pendulum (static frame + swinging part tagged Hazard) ----
        {
            const float length = 4.5f, pivotHeight = 5.6f;
            GameObject root = new GameObject("Pendulum");
            Prim(PrimitiveType.Cube, "PostLeft", root.transform, new Vector3(-5.5f, pivotHeight / 2f, 0f), new Vector3(0.4f, pivotHeight, 0.4f), mWall);
            Prim(PrimitiveType.Cube, "PostRight", root.transform, new Vector3(5.5f, pivotHeight / 2f, 0f), new Vector3(0.4f, pivotHeight, 0.4f), mWall);
            Prim(PrimitiveType.Cube, "Beam", root.transform, new Vector3(0f, pivotHeight + 0.2f, 0f), new Vector3(11.4f, 0.4f, 0.4f), mWall);
            GameObject swing = Empty("Swing", root.transform, new Vector3(0f, pivotHeight, 0f));
            swing.tag = "Hazard";
            swing.AddComponent<Rigidbody>().isKinematic = true;
            swing.AddComponent<Pendulum>();
            Prim(PrimitiveType.Cylinder, "Rod", swing.transform, new Vector3(0f, -length / 2f, 0f), new Vector3(0.14f, length / 2f, 0.14f), mMetal);
            Prim(PrimitiveType.Sphere, "Ball", swing.transform, new Vector3(0f, -length, 0f), Vector3.one * 1.7f, mHazard, true);
            pPendulum = SavePrefab(root, "Pendulum");
        }

        // ---- Spike trap (the Spikes child is a trigger tagged Hazard) ----
        {
            GameObject root = new GameObject("SpikeTrap");
            SpikeTrap trap = root.AddComponent<SpikeTrap>();
            Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.02f, 0f), new Vector3(1.9f, 0.06f, 1.9f), mWall);
            GameObject spikes = Empty("Spikes", root.transform, new Vector3(0f, -0.55f, 0f));
            spikes.tag = "Hazard";
            BoxCollider col = spikes.AddComponent<BoxCollider>();
            col.isTrigger = true; col.size = new Vector3(1.7f, 0.9f, 1.7f);
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                    Prim(PrimitiveType.Cube, "Spike", spikes.transform, new Vector3(x * 0.6f, 0f, z * 0.6f), new Vector3(0.22f, 0.7f, 0.22f), mMetal, false, new Vector3(0f, 45f, 0f));
            Set(trap, "spikes", spikes);
            pSpikeTrap = SavePrefab(root, "SpikeTrap");
        }

        // ---- Moving platform ----
        {
            GameObject root = new GameObject("MovingPlatform");
            root.tag = "Platform";
            root.AddComponent<Rigidbody>().isKinematic = true;
            root.AddComponent<MoveBackAndForth>();
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.25f, 0f); col.size = new Vector3(3f, 0.5f, 3f);
            Prim(PrimitiveType.Cube, "Deck", root.transform, new Vector3(0f, -0.25f, 0f), new Vector3(3f, 0.5f, 3f), mPlatform);
            Prim(PrimitiveType.Cube, "Marker", root.transform, new Vector3(0f, 0.01f, 0f), new Vector3(1.2f, 0.02f, 1.2f), mStripe);
            pPlatform = SavePrefab(root, "MovingPlatform");
        }

        // ---- Crusher (sliding hazard block) ----
        {
            GameObject root = new GameObject("Crusher");
            root.tag = "Hazard";
            root.AddComponent<Rigidbody>().isKinematic = true;
            MoveBackAndForth mover = root.AddComponent<MoveBackAndForth>();
            Set(mover, "moveOffset", new Vector3(7f, 0f, 0f));
            Set(mover, "tripTime", 1.8f);
            Prim(PrimitiveType.Cube, "Block", root.transform, new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 1.2f), mHazard, true);
            Prim(PrimitiveType.Cube, "Band", root.transform, new Vector3(0f, 1f, 0f), new Vector3(3.05f, 0.4f, 1.25f), mMetal);
            pCrusher = SavePrefab(root, "Crusher");
        }

        // ---- Boulder + spawner ----
        {
            GameObject boulder = Prim(PrimitiveType.Sphere, "Boulder", null, Vector3.zero, Vector3.one * 1.6f, mBoulder, true);
            boulder.tag = "Hazard";
            Rigidbody rb = boulder.AddComponent<Rigidbody>();
            rb.mass = 5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Set(boulder.AddComponent<Boulder>(), "explosionParticle", Particles(fxBreak));
            pBoulder = SavePrefab(boulder, "Boulder");

            GameObject root = new GameObject("BoulderSpawner");
            ObjectPool pool = root.AddComponent<ObjectPool>();
            Set(pool, "objectToPool", pBoulder);
            Set(pool, "amountToPool", 6);
            Set(root.AddComponent<SpawnManager>(), "boulderPool", pool);
            Prim(PrimitiveType.Cube, "PostLeft", root.transform, new Vector3(-5.5f, 0.5f, 0f), new Vector3(0.5f, 3f, 0.5f), mWall);
            Prim(PrimitiveType.Cube, "PostRight", root.transform, new Vector3(5.5f, 0.5f, 0f), new Vector3(0.5f, 3f, 0.5f), mWall);
            Prim(PrimitiveType.Cube, "Beam", root.transform, new Vector3(0f, 2.2f, 0f), new Vector3(11.5f, 0.6f, 1f), mHazard);
            pBoulderSpawner = SavePrefab(root, "BoulderSpawner");
        }

        // ---- Checkpoint ----
        {
            GameObject root = new GameObject("Checkpoint");
            root.tag = "Checkpoint";
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true; col.center = new Vector3(0f, 2f, 0f); col.size = new Vector3(10f, 4f, 1.5f);
            Checkpoint cp = root.AddComponent<Checkpoint>();
            Prim(PrimitiveType.Cube, "FloorStripe", root.transform, new Vector3(0f, 0.01f, 0f), new Vector3(10f, 0.02f, 0.35f), mStripe);
            Prim(PrimitiveType.Cylinder, "Pole", root.transform, new Vector3(-4.6f, 1.5f, 0f), new Vector3(0.15f, 1.5f, 0.15f), mMetal);
            GameObject flag = Prim(PrimitiveType.Cube, "Flag", root.transform, new Vector3(-4.0f, 2.6f, 0f), new Vector3(1.1f, 0.65f, 0.08f), mFlagOff);
            GameObject respawn = Empty("RespawnPoint", root.transform, new Vector3(0f, 1.2f, 0f));
            Set(cp, "respawnPoint", respawn.transform);
            Set(cp, "flag", flag);
            Set(cp, "activeMaterial", mFlagOn);
            pCheckpoint = SavePrefab(root, "Checkpoint");
        }

        // ---- Goal (the player detects it through its tag) ----
        {
            GameObject root = new GameObject("Goal");
            root.tag = "Goal";
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.isTrigger = true; col.center = new Vector3(0f, 2f, 0f); col.size = new Vector3(3.5f, 4f, 3.5f);
            Prim(PrimitiveType.Cylinder, "Pad", root.transform, new Vector3(0f, 0.05f, 0f), new Vector3(4f, 0.05f, 4f), mGoal);
            GameObject crystal = Prim(PrimitiveType.Cube, "Crystal", root.transform, new Vector3(0f, 2.2f, 0f), Vector3.one * 0.9f, mGoal, false, new Vector3(45f, 0f, 45f));
            RotateObject rot = crystal.AddComponent<RotateObject>();
            Set(rot, "rotationSpeed", 120f);
            Set(rot, "bobHeight", 0.25f);
            GameObject sparkles = MakeParticles("Sparkles", new Color(1f, 0.85f, 0.3f), 0, 1.5f, 0.15f, 1.6f, -0.4f, 1.6f, true, 14f);
            sparkles.transform.SetParent(root.transform, false);
            sparkles.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            pGoal = SavePrefab(root, "Goal");
        }
    }

    static GameObject BuildTargetPrefab(string name, bool moving)
    {
        GameObject root = new GameObject(name);
        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.3f, 0f); col.size = new Vector3(1.6f, 1.6f, 0.35f);
        Target target = root.AddComponent<Target>();
        SfxSource(root);
        Prim(PrimitiveType.Cylinder, "Post", root.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.2f, 0.3f, 0.2f), mMetal);
        Vector3 faceZ = new Vector3(90f, 0f, 0f);
        GameObject outer = Prim(PrimitiveType.Cylinder, "RingOuter", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(1.6f, 0.06f, 1.6f), mTargetRed, false, faceZ);
        Prim(PrimitiveType.Cylinder, "RingMiddle", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(1.05f, 0.08f, 1.05f), mTargetWhite, false, faceZ);
        GameObject center = Prim(PrimitiveType.Cylinder, "Bullseye", root.transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.5f, 0.1f, 0.5f), mTargetRed, false, faceZ);
        Set(target, "ringRenderers", new Object[] { outer.GetComponent<Renderer>(), center.GetComponent<Renderer>() });
        Set(target, "hitMaterial", mTargetActive);
        Set(target, "hitParticle", Particles(fxHit));
        Set(target, "hitSound", Clip("sfx_hit"));
        if (moving)
        {
            root.AddComponent<Rigidbody>().isKinematic = true;
            MoveBackAndForth mover = root.AddComponent<MoveBackAndForth>();
            Set(mover, "moveOffset", new Vector3(8f, 0f, 0f));
            Set(mover, "tripTime", 2f);
            Prim(PrimitiveType.Cube, "Cart", root.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.8f, 0.2f, 0.5f), mWall);
        }
        return SavePrefab(root, name);
    }

    // ---- Spear model (visual only) built from the imported Quaternius mesh ----
    static GameObject BuildSpearModel()
    {
        const float targetLength = 1.7f;
        GameObject root = new GameObject("SpearModel");
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Spear.obj");
        MeshFilter[] filters = model != null ? model.GetComponentsInChildren<MeshFilter>() : new MeshFilter[0];

        if (filters.Length == 0)
        {
            // Fallback: primitive spear if the model is missing.
            Prim(PrimitiveType.Cylinder, "Shaft", root.transform, Vector3.zero, new Vector3(0.07f, targetLength / 2f, 0.07f), mLightWood, false, new Vector3(90f, 0f, 0f));
            Prim(PrimitiveType.Cube, "Tip", root.transform, new Vector3(0f, 0f, targetLength / 2f), new Vector3(0.16f, 0.05f, 0.35f), mSteel);
            return SavePrefab(root, "SpearModel");
        }

        GameObject meshRoot = Empty("Mesh", root.transform, Vector3.zero);
        Material[] order = { mDarkWood, mLightWood, mSteel, mLightSteel };
        Bounds bounds = new Bounds();
        bool hasBounds = false;
        Vector3 tipSum = Vector3.zero;
        int tipCount = 0, matIndex = 0;

        foreach (MeshFilter mf in filters)
        {
            Mesh mesh = mf.sharedMesh;
            MeshRenderer source = mf.GetComponent<MeshRenderer>();
            Matrix4x4 toModel = model.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;

            GameObject part = Empty(mf.name, meshRoot.transform, Vector3.zero);
            part.transform.localPosition = toModel.GetColumn(3);
            part.transform.localRotation = toModel.rotation;
            part.transform.localScale = toModel.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;

            Material[] srcMats = source != null ? source.sharedMaterials : new Material[mesh.subMeshCount];
            Material[] mats = new Material[mesh.subMeshCount];
            Vector3[] verts = mesh.vertices;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                string matName = s < srcMats.Length && srcMats[s] != null ? srcMats[s].name : "";
                Material mapped;
                if (matName.Contains("DarkWood")) mapped = mDarkWood;
                else if (matName.Contains("LightWood")) mapped = mLightWood;
                else if (matName.Contains("LightSteel")) mapped = mLightSteel;
                else if (matName.Contains("Steel")) mapped = mSteel;
                else mapped = order[Mathf.Min(matIndex, order.Length - 1)];
                matIndex++;
                mats[s] = mapped;

                bool isTip = mapped == mSteel || mapped == mLightSteel;
                foreach (int index in mesh.GetIndices(s))
                {
                    Vector3 p = toModel.MultiplyPoint3x4(verts[index]);
                    if (!hasBounds) { bounds = new Bounds(p, Vector3.zero); hasBounds = true; }
                    else bounds.Encapsulate(p);
                    if (isTip) { tipSum += p; tipCount++; }
                }
            }
            part.AddComponent<MeshRenderer>().sharedMaterials = mats;
        }

        // Orient so the long axis points along +Z with the steel tip in front, centre it, and normalise the length.
        Vector3 size = bounds.size;
        int axis = size.x > size.y ? (size.x > size.z ? 0 : 2) : (size.y > size.z ? 1 : 2);
        Vector3 axisDir = Vector3.zero;
        axisDir[axis] = 1f;
        if (tipCount > 0 && Vector3.Dot(tipSum / tipCount - bounds.center, axisDir) < 0f) axisDir = -axisDir;
        Quaternion rotation = Quaternion.FromToRotation(axisDir, Vector3.forward);
        float scale = targetLength / size[axis];
        meshRoot.transform.localRotation = rotation;
        meshRoot.transform.localScale = Vector3.one * scale;
        meshRoot.transform.localPosition = -(rotation * (bounds.center * scale));
        return SavePrefab(root, "SpearModel");
    }

    static GameObject BuildSpear()
    {
        GameObject root = new GameObject("Spear");
        root.tag = "Spear";
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.2f;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.direction = 2; col.radius = 0.1f; col.height = 1.7f;
        Spear spear = root.AddComponent<Spear>();
        Nest(pSpearModel, root.transform, Vector3.zero, null, "Model");

        GameObject trailGo = Empty("Trail", root.transform, new Vector3(0f, 0f, -0.6f));
        TrailRenderer trail = trailGo.AddComponent<TrailRenderer>();
        trail.time = 0.18f;
        trail.startWidth = 0.14f;
        trail.endWidth = 0f;
        trail.sharedMaterial = mParticle;
        trail.startColor = Color.white;
        trail.endColor = new Color(1f, 1f, 1f, 0.2f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Set(spear, "hitParticle", Particles(fxHit));
        return SavePrefab(root, "Spear");
    }

    static GameObject BuildPlayer()
    {
        string pmPath = MatDir + "/PlayerSlippery.physicMaterial";
        PhysicsMaterial slippery = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(pmPath);
        if (slippery == null)
        {
            slippery = new PhysicsMaterial("PlayerSlippery");
            AssetDatabase.CreateAsset(slippery, pmPath);
        }
        slippery.dynamicFriction = 0f;
        slippery.staticFriction = 0f;
        slippery.bounciness = 0f;
        slippery.frictionCombine = PhysicsMaterialCombine.Minimum;
        slippery.bounceCombine = PhysicsMaterialCombine.Minimum;
        EditorUtility.SetDirty(slippery);

        GameObject root = new GameObject("Player");
        root.tag = "Player";
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.height = 2f; col.radius = 0.5f;
        col.sharedMaterial = slippery;
        SfxSource(root);

        PlayerController controller = root.AddComponent<PlayerController>();

        GameObject body = Prim(PrimitiveType.Capsule, "Body", root.transform, Vector3.zero, Vector3.one, mPlayer);
        GameObject visor = Prim(PrimitiveType.Cube, "Visor", root.transform, new Vector3(0f, 0.5f, 0.4f), new Vector3(0.6f, 0.22f, 0.3f), mPlayerAccent);
        GameObject pack = Prim(PrimitiveType.Cube, "Quiver", root.transform, new Vector3(0f, 0.15f, -0.45f), new Vector3(0.45f, 0.8f, 0.25f), mCrateDark);
        GameObject throwPoint = Empty("ThrowPoint", root.transform, new Vector3(0f, 0.3f, 0.95f));
        GameObject held = Nest(pSpearModel, root.transform, new Vector3(0.62f, 0.2f, 0.25f), new Vector3(-12f, 0f, 0f), "HeldSpear");
        GameObject reticle = Prim(PrimitiveType.Cylinder, "AimReticle", root.transform, new Vector3(0f, -0.9f, 3f), new Vector3(0.55f, 0.02f, 0.55f), mReticle);
        reticle.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Set(controller, "throwPoint", throwPoint.transform);
        Set(controller, "heldSpear", held);
        Set(controller, "aimReticle", reticle);
        Set(controller, "bodyRenderers", new Object[] { body.GetComponent<Renderer>(), visor.GetComponent<Renderer>(), pack.GetComponent<Renderer>() });
        Set(controller, "hurtParticle", Particles(fxDamage));
        Set(controller, "gemParticle", Particles(fxCollect));
        Set(controller, "heartParticle", Particles(fxHeal));
        Set(controller, "checkpointParticle", Particles(fxHit));
        Set(controller, "winParticle", Particles(fxWin));
        Set(controller, "jumpSound", Clip("sfx_jump"));
        Set(controller, "throwSound", Clip("sfx_throw"));
        Set(controller, "hurtSound", Clip("sfx_damage"));
        Set(controller, "gemSound", Clip("sfx_gem"));
        Set(controller, "heartSound", Clip("sfx_heal"));
        Set(controller, "checkpointSound", Clip("sfx_checkpoint"));
        return SavePrefab(root, "Player");
    }
}
