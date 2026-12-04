using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene construction: main menu and the three obstacle-course levels.
public static partial class SpearsGameBuilder
{
    const float HalfWidth = 5f;

    /// <summary>Holds the hierarchy groups of the level being built.</summary>
    class Level
    {
        public Scene scene;
        public Transform environment, obstacles, interactables, collectibles, checkpoints, hints, managers;
        public GameManager gameManager;
    }

    // ---------------- Shared placement helpers ----------------

    static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, Vector3? euler = null, string name = null)
    {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = pos;
        if (euler.HasValue) go.transform.eulerAngles = euler.Value;
        if (name != null) go.name = name;
        return go;
    }

    static GameObject Block(GameObject prefab, Transform parent, string name, Vector3 center, Vector3 size, Material mat = null)
    {
        GameObject go = Place(prefab, parent, center, null, name);
        go.transform.localScale = size;
        if (mat != null) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Floor slab spanning the course width from zMin to zMax, plus side walls.</summary>
    static void Floor(Level l, string name, float zMin, float zMax, float topY = 0f, float thickness = 1f,
        float xMin = -HalfWidth, float xMax = HalfWidth, bool walls = true, Material mat = null)
    {
        float length = zMax - zMin, zMid = (zMin + zMax) / 2f;
        Block(pFloor, l.environment, name, new Vector3((xMin + xMax) / 2f, topY - thickness / 2f, zMid),
            new Vector3(xMax - xMin, thickness, length), mat);
        if (!walls) return;
        Block(pWall, l.environment, name + "_WallL", new Vector3(xMin - 0.25f, topY + 1f - thickness / 2f + 0.5f, zMid), new Vector3(0.5f, 2f + thickness - 1f, length));
        Block(pWall, l.environment, name + "_WallR", new Vector3(xMax + 0.25f, topY + 1f - thickness / 2f + 0.5f, zMid), new Vector3(0.5f, 2f + thickness - 1f, length));
    }

    static void EndWall(Level l, string name, float z, float topY = 0f, float height = 3f)
    {
        Block(pWall, l.environment, name, new Vector3(0f, topY + height / 2f, z), new Vector3(HalfWidth * 2f + 1f, height, 0.5f));
    }

    /// <summary>Wall across the path with an opening from openMin to openMax (x).</summary>
    static void WallWithOpening(Level l, string name, float z, float openMin, float openMax, float topY = 0f, float height = 4f, float depth = 0.9f)
    {
        if (openMin > -HalfWidth)
            Block(pWall, l.environment, name + "_L", new Vector3((-HalfWidth + openMin) / 2f, topY + height / 2f, z), new Vector3(openMin + HalfWidth, height, depth));
        if (openMax < HalfWidth)
            Block(pWall, l.environment, name + "_R", new Vector3((HalfWidth + openMax) / 2f, topY + height / 2f, z), new Vector3(HalfWidth - openMax, height, depth));
    }

    static void Gems(Level l, float y, params Vector2[] xz)
    {
        foreach (Vector2 p in xz) Place(pGem, l.collectibles, new Vector3(p.x, y + 1f, p.y));
    }

    static void Hint(Level l, float z, string message, float topY = 0f, float duration = 6f)
    {
        GameObject go = new GameObject("Hint (z=" + z + ")");
        go.transform.SetParent(l.hints, false);
        go.transform.position = new Vector3(0f, topY + 2f, z);
        go.transform.localScale = new Vector3(HalfWidth * 2f, 4f, 1.5f);
        go.AddComponent<BoxCollider>().isTrigger = true;
        HintTrigger hint = go.AddComponent<HintTrigger>();
        Set(hint, "message", message);
        Set(hint, "duration", duration);
    }

    static void SpikeRow(Level l, string name, float z, float topY, float delayStep, bool reverse = false, float baseDelay = 0f)
    {
        GameObject row = new GameObject(name);
        row.transform.SetParent(l.obstacles, false);
        row.transform.position = new Vector3(0f, topY, z);
        for (int i = 0; i < 5; i++)
        {
            GameObject trap = Place(pSpikeTrap, row.transform, new Vector3(-4f + i * 2f, topY, z));
            Set(trap.GetComponent<SpikeTrap>(), "startDelay", baseDelay + (reverse ? 4 - i : i) * delayStep);
        }
    }

    static GameObject MoverAt(GameObject prefab, Transform parent, Vector3 pos, Vector3 offset, float trip, float phase = 0f, string name = null)
    {
        GameObject go = Place(prefab, parent, pos, null, name);
        MoveBackAndForth m = go.GetComponent<MoveBackAndForth>();
        Set(m, "moveOffset", offset);
        Set(m, "tripTime", trip);
        Set(m, "startDelay", phase * trip);
        return go;
    }

    static void GateWithTargets(Level l, float z, float topY, params Target[] targets)
    {
        WallWithOpening(l, "GateWall", z, -2.5f, 2.5f, topY, 4.5f);
        GameObject gate = Place(pGate, l.interactables, new Vector3(0f, topY, z));
        Set(gate.GetComponent<Gate>(), "targets", targets);
    }

    // ---------------- Level scaffolding ----------------

    static Level BeginLevel(int number, string levelName, string nextScene, Vector3 start, float courseLength)
    {
        Level l = new Level();
        l.scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Lighting & camera (created by the default scene setup)
        Light sun = Object.FindFirstObjectByType<Light>();
        sun.name = "Directional Light";
        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        sun.shadows = LightShadows.Soft;
        sun.intensity = 1.2f;

        Camera cam = Camera.main;
        cam.transform.SetPositionAndRotation(start + new Vector3(0f, 12f, -7.5f), Quaternion.Euler(54f, 0f, 0f));
        cam.fieldOfView = 60f;
        cam.farClipPlane = 200f;
        FollowPlayer follow = cam.gameObject.AddComponent<FollowPlayer>();
        AddMusic(cam.gameObject);

        l.managers = new GameObject("--- Managers ---").transform;
        l.environment = new GameObject("--- Environment ---").transform;
        l.obstacles = new GameObject("--- Obstacles ---").transform;
        l.interactables = new GameObject("--- Interactables ---").transform;
        l.collectibles = new GameObject("--- Collectibles ---").transform;
        l.checkpoints = new GameObject("--- Checkpoints & Goal ---").transform;
        l.hints = new GameObject("--- Hint Triggers ---").transform;

        // Player (kept at the top level and named "Player" so scripts can GameObject.Find it)
        GameObject player = Place(pPlayer, null, start);
        player.transform.SetSiblingIndex(2);
        Set(follow, "player", player);

        // Managers
        Place(pMainManager, l.managers, Vector3.zero);
        GameObject gm = new GameObject("Game Manager");
        gm.transform.SetParent(l.managers, false);
        l.gameManager = gm.AddComponent<GameManager>();
        SfxSource(gm);
        GameObject poolGo = new GameObject("Spear Pool");
        poolGo.transform.SetParent(l.managers, false);
        ObjectPool pool = poolGo.AddComponent<ObjectPool>();
        Set(pool, "objectToPool", pSpear);
        Set(pool, "amountToPool", 8);
        Set(player.GetComponent<PlayerController>(), "spearPool", pool);

        // UI
        GameObject canvas = Place(pCanvas, null, Vector3.zero);
        CreateEventSystem(null);
        WireGameManager(l.gameManager, canvas);

        Set(l.gameManager, "levelNumber", number);
        Set(l.gameManager, "levelName", levelName);
        Set(l.gameManager, "nextSceneName", nextScene);
        Set(l.gameManager, "levelCompleteSound", Clip("sfx_level"));
        Set(l.gameManager, "winSound", Clip("sfx_win"));
        Set(l.gameManager, "gameOverSound", Clip("sfx_lose"));

        // Lava far below the course + the fall zone that catches the player.
        float zMid = courseLength / 2f - 6f;
        GameObject lava = Prim(PrimitiveType.Cube, "Lava", l.environment, new Vector3(0f, -4f, zMid), new Vector3(60f, 0.5f, courseLength + 60f), mLava);
        lava.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject fall = new GameObject("FallZone");
        fall.tag = "FallZone";
        fall.transform.SetParent(l.environment, false);
        fall.transform.position = new Vector3(0f, -3.5f, zMid);
        BoxCollider fc = fall.AddComponent<BoxCollider>();
        fc.isTrigger = true;
        fc.size = new Vector3(80f, 2f, courseLength + 80f);

        return l;
    }

    /// <summary>Background music lives on the Main Camera, next to the Audio Listener.</summary>
    static void AddMusic(GameObject camera)
    {
        AudioSource music = camera.AddComponent<AudioSource>();
        music.clip = Clip("music_loop");
        music.loop = true;
        music.playOnAwake = true;
        music.volume = 0.3f;
    }

    static void EndLevel(Level l, string sceneName)
    {
        EditorSceneManager.MarkSceneDirty(l.scene);
        EditorSceneManager.SaveScene(l.scene, $"{SceneDir}/{sceneName}.unity");
    }

    // =====================================================================
    //  LEVEL 1 - Training Grounds (teaches every mechanic, gentle)
    // =====================================================================
    static void BuildLevel1()
    {
        Level l = BeginLevel(1, "Training Grounds", "Level2", new Vector3(0f, 1.1f, 0f), 80f);

        Floor(l, "Floor_A", -6f, 46f);
        Floor(l, "Floor_B", 49.5f, 76f, 0f, 1f, -HalfWidth, HalfWidth, true, mGroundAlt);
        EndWall(l, "StartWall", -6.25f);
        EndWall(l, "EndWall", 76.25f);

        Hint(l, 1f, "WASD to move.  Aim with the MOUSE.  LEFT CLICK throws a spear.  Collect gems for points!");
        Gems(l, 0f, new Vector2(0f, 5f), new Vector2(0f, 8f), new Vector2(0f, 11f));

        // Crate barricade
        Hint(l, 11.5f, "Crates block the way. Throw spears to smash them!");
        WallWithOpening(l, "CrateWall", 16f, -2f, 2f, 0f, 3f);
        Place(pCrate, l.interactables, new Vector3(-1f, 0f, 16f));
        Place(pCrate, l.interactables, new Vector3(1f, 0f, 16f));
        Gems(l, 0f, new Vector2(0f, 19f));

        Place(pCheckpoint, l.checkpoints, new Vector3(0f, 0f, 22f));

        // Spikes
        Hint(l, 23.5f, "Spikes! Wait for them to drop, then run across.");
        SpikeRow(l, "SpikeRow_1", 27f, 0f, 0f);
        Gems(l, 0f, new Vector2(-3f, 30f), new Vector2(3f, 30f));

        // Spinner
        Hint(l, 31.5f, "Spinning bar: JUMP over it with SPACE. LEFT SHIFT dashes.");
        GameObject spinner = Place(pSpinner, l.obstacles, new Vector3(0f, 0f, 36.5f));
        Set(spinner.GetComponent<Spinner>(), "rotationSpeed", 70f);
        Place(pHeart, l.collectibles, new Vector3(4f, 1f, 41.5f));

        // Gap
        Hint(l, 43f, "Jump the gap! Falling costs 1 health and sends you back to the last checkpoint.");
        Gems(l, 1.3f, new Vector2(0f, 47.75f));
        Place(pCheckpoint, l.checkpoints, new Vector3(0f, 0f, 51.5f));

        // Target + gate
        Hint(l, 53.5f, "Hit the red TARGET with a spear to open the gate.");
        Target t1 = Place(pTarget, l.interactables, new Vector3(3.6f, 0f, 59f)).GetComponent<Target>();
        GateWithTargets(l, 63f, 0f, t1);
        Gems(l, 0f, new Vector2(-1.5f, 67f), new Vector2(1.5f, 67f));

        Place(pGoal, l.checkpoints, new Vector3(0f, 0f, 72f));
        EndLevel(l, "Level1");
    }

    // =====================================================================
    //  LEVEL 2 - Lava Gauntlet (pendulums, moving platforms, crushers)
    // =====================================================================
    static void BuildLevel2()
    {
        Level l = BeginLevel(2, "Lava Gauntlet", "Level3", new Vector3(0f, 1.1f, 0f), 86f);

        Floor(l, "Floor_A", -6f, 16f);
        Floor(l, "Island", 21.5f, 25f, 0f, 1f, -2f, 2f, false, mGroundAlt);
        Floor(l, "Floor_B", 31.5f, 78f);
        EndWall(l, "StartWall", -6.25f);
        EndWall(l, "EndWall", 78.25f);

        Hint(l, 1f, "Swinging hammers ahead. Watch the rhythm and run through the gap.");
        Gems(l, 0f, new Vector2(-2f, 3f), new Vector2(2f, 3f), new Vector2(0f, 9.5f));
        Place(pPendulum, l.obstacles, new Vector3(0f, 0f, 7f));
        GameObject p2 = Place(pPendulum, l.obstacles, new Vector3(0f, 0f, 12f));
        Set(p2.GetComponentInChildren<Pendulum>(), "startOffset", 1.6f);

        // Lava crossing on moving platforms
        Hint(l, 14f, "Ride the moving platforms across the lava. Time your jumps!");
        MoverAt(pPlatform, l.obstacles, new Vector3(-3f, 0f, 18.5f), new Vector3(6f, 0f, 0f), 2.6f, 0f, "MovingPlatform_1");
        Gems(l, 0f, new Vector2(0f, 23.25f));
        MoverAt(pPlatform, l.obstacles, new Vector3(3f, 0f, 28f), new Vector3(-6f, 0f, 0f), 2.3f, 0.5f, "MovingPlatform_2");

        Place(pCheckpoint, l.checkpoints, new Vector3(0f, 0f, 33.5f));
        Place(pHeart, l.collectibles, new Vector3(-4f, 1f, 35.5f));

        // Crushers
        Hint(l, 35.5f, "Sliding crushers: wait for an opening, then go.");
        MoverAt(pCrusher, l.obstacles, new Vector3(-3.5f, 0f, 39.5f), new Vector3(7f, 0f, 0f), 1.8f, 0f, "Crusher_1");
        Gems(l, 0f, new Vector2(0f, 42f));
        MoverAt(pCrusher, l.obstacles, new Vector3(3.5f, 0f, 44.5f), new Vector3(-7f, 0f, 0f), 1.5f, 0.3f, "Crusher_2");

        // Spike waves
        SpikeRow(l, "SpikeRow_1", 50f, 0f, 0.35f);
        SpikeRow(l, "SpikeRow_2", 52f, 0f, 0.35f, true);
        Gems(l, 0f, new Vector2(-3f, 55.5f), new Vector2(3f, 55.5f));

        // Two targets: one moving, one hidden behind a crate
        Hint(l, 55.5f, "Two targets: one is moving, the other hides behind a crate.");
        Target moving = MoverAt(pMovingTarget, l.interactables, new Vector3(-4f, 0f, 58.5f), new Vector3(8f, 0f, 0f), 2.2f).GetComponent<Target>();
        Place(pCrate, l.interactables, new Vector3(3.9f, 0f, 60.5f));
        Target hidden = Place(pTarget, l.interactables, new Vector3(3.9f, 0f, 63.5f), null, "Target_BehindCrate").GetComponent<Target>();
        GateWithTargets(l, 66f, 0f, moving, hidden);

        Gems(l, 0f, new Vector2(0f, 70f));
        Place(pGoal, l.checkpoints, new Vector3(0f, 0f, 74f));
        EndLevel(l, "Level2");
    }

    // =====================================================================
    //  LEVEL 3 - Spear Summit (boulder ramp, fast spinners, ferry, 3-target gate)
    // =====================================================================
    static void BuildLevel3()
    {
        const float top = 4f;
        Level l = BeginLevel(3, "Spear Summit", "", new Vector3(0f, 1.1f, 0f), 106f);

        Floor(l, "Floor_A", -6f, 10f);
        EndWall(l, "StartWall", -6.25f);

        // Ramp from (z=10, y=0) up to (z=30, y=4)
        {
            float run = 20f, rise = top;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + rise * rise);
            Quaternion rot = Quaternion.Euler(-angle, 0f, 0f);
            Vector3 mid = new Vector3(0f, rise / 2f, 10f + run / 2f);
            Vector3 normal = rot * Vector3.up;
            GameObject ramp = Block(pFloor, l.environment, "Ramp", mid - normal * 0.5f, new Vector3(HalfWidth * 2f, 1f, length + 0.2f), mGroundAlt);
            ramp.transform.rotation = rot;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject wall = Block(pWall, l.environment, side < 0 ? "Ramp_WallL" : "Ramp_WallR",
                    mid + normal * 0.5f + Vector3.right * side * (HalfWidth + 0.25f), new Vector3(0.5f, 3f, length + 0.2f));
                wall.transform.rotation = rot;
            }
        }

        Floor(l, "Plateau_B", 30f, 56f, top, 8f);
        Floor(l, "Plateau_C", 68f, 98f, top, 8f, -HalfWidth, HalfWidth, true, mGroundAlt);
        EndWall(l, "EndWall", 98.25f, top);

        Hint(l, 1f, "Boulders roll down the ramp! Dodge them, or shatter them with a spear.");
        Gems(l, 0f, new Vector2(-2f, 4f), new Vector2(2f, 4f));
        Gems(l, 1.2f, new Vector2(-3f, 16f));
        Gems(l, 2.4f, new Vector2(3f, 22f));

        GameObject spawner = Place(pBoulderSpawner, l.obstacles, new Vector3(0f, top + 1f, 31.5f), new Vector3(0f, 180f, 0f));
        Set(spawner.GetComponent<SpawnManager>(), "spawnInterval", 2.2f);

        Place(pCheckpoint, l.checkpoints, new Vector3(0f, top, 34f));
        Place(pHeart, l.collectibles, new Vector3(4f, top + 1f, 36f));

        // Double spinners
        GameObject s1 = Place(pSpinner, l.obstacles, new Vector3(0f, top, 40f), null, "Spinner_1");
        Set(s1.GetComponent<Spinner>(), "rotationSpeed", 110f);
        Gems(l, top, new Vector2(0f, 44f));
        GameObject s2 = Place(pSpinner, l.obstacles, new Vector3(0f, top, 48f), null, "Spinner_2");
        Set(s2.GetComponent<Spinner>(), "rotationSpeed", -130f);

        SpikeRow(l, "SpikeRow_1", 53f, top, 0.3f);

        // Ferry across the gap, guarded by a pendulum
        Hint(l, 54.5f, "Ride the ferry. Mind the hammer in the middle!", top);
        MoverAt(pPlatform, l.obstacles, new Vector3(0f, top, 58f), new Vector3(0f, 0f, 8f), 3.2f, 0f, "Ferry");
        Place(pPendulum, l.obstacles, new Vector3(0f, top, 62f));

        Place(pCheckpoint, l.checkpoints, new Vector3(0f, top, 70f));
        Place(pHeart, l.collectibles, new Vector3(-4f, top + 1f, 72f));
        MoverAt(pCrusher, l.obstacles, new Vector3(-3.5f, top, 75.5f), new Vector3(7f, 0f, 0f), 1.4f, 0f, "Crusher_1");
        Gems(l, top, new Vector2(0f, 78f));

        // Final gate: three targets
        Hint(l, 78.5f, "Final gate: hit all THREE targets.", top);
        Target moving = MoverAt(pMovingTarget, l.interactables, new Vector3(-4f, top, 80.5f), new Vector3(8f, 0f, 0f), 1.7f).GetComponent<Target>();
        Place(pCrate, l.interactables, new Vector3(-3.9f, top, 83f));
        Place(pCrate, l.interactables, new Vector3(3.9f, top, 83f));
        Target left = Place(pTarget, l.interactables, new Vector3(-3.9f, top, 86f), null, "Target_Left").GetComponent<Target>();
        Target right = Place(pTarget, l.interactables, new Vector3(3.9f, top, 86f), null, "Target_Right").GetComponent<Target>();
        GateWithTargets(l, 88.5f, top, moving, left, right);

        Gems(l, top, new Vector2(-2f, 91.5f), new Vector2(2f, 91.5f));
        Place(pGoal, l.checkpoints, new Vector3(0f, top, 94.5f));
        EndLevel(l, "Level3");
    }

    // =====================================================================
    //  MAIN MENU
    // =====================================================================
    static void BuildMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        Light sun = Object.FindFirstObjectByType<Light>();
        sun.transform.rotation = Quaternion.Euler(45f, -140f, 0f);
        sun.shadows = LightShadows.Soft;

        Camera cam = Camera.main;
        cam.transform.SetPositionAndRotation(new Vector3(-3.2f, 2.2f, -6.5f), Quaternion.Euler(8f, 12f, 0f));
        cam.fieldOfView = 50f;

        Transform display = new GameObject("--- Display ---").transform;
        Prim(PrimitiveType.Cylinder, "Pedestal", display, new Vector3(0f, 0.25f, 0f), new Vector3(3.5f, 0.25f, 3.5f), mWall, true);
        Prim(PrimitiveType.Cube, "Ground", display, new Vector3(0f, -0.5f, 10f), new Vector3(60f, 1f, 60f), mGround, true);
        Prim(PrimitiveType.Cube, "Lava", display, new Vector3(0f, -0.2f, 60f), new Vector3(200f, 0.5f, 60f), mLava);

        GameObject spear = Place(pSpearModel, display, new Vector3(0f, 2f, 0f), new Vector3(-55f, 0f, 0f), "DisplaySpear");
        spear.transform.localScale = Vector3.one * 2.2f;
        Set(spear.AddComponent<RotateObject>(), "rotationSpeed", 50f);

        Place(pGem, display, new Vector3(-1.6f, 1.2f, 0.5f));
        Place(pGem, display, new Vector3(1.7f, 1.2f, -0.3f));
        Place(pHeart, display, new Vector3(3.2f, 1.2f, 2.5f));
        Place(pSpinner, display, new Vector3(2f, 0f, 9f));
        Prim(PrimitiveType.Cube, "Crate", display, new Vector3(-3.5f, 1f, 4f), Vector3.one * 2f, mCrate, false, new Vector3(0f, 25f, 0f));

        AddMusic(cam.gameObject);
        Place(pMainManager, null, Vector3.zero);
        BuildMenuCanvas(null);
        CreateEventSystem(null);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, $"{SceneDir}/MainMenu.unity");
    }
}
