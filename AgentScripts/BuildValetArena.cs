using System;
using System.IO;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Entities;
using ValetNgebut.Input;
using ValetNgebut.UI;
using ValetNgebut.World;

public static class BuildValetArena
{
    private const string SpritesDir = "Assets/2D";
    private const string DataDir = "Assets/Data";
    private const string PrefabsDir = "Assets/Prefabs";
    private const string UiDir = "Assets/UI";
    private const string MainScenePath = "Assets/Scenes/MainGame.unity";

    public static string BuildAll()
    {
        EnsureFolder(SpritesDir);
        EnsureFolder(DataDir);
        EnsureFolder(PrefabsDir);
        EnsureFolder(UiDir);

        Sprite squareSprite = CreateOrLoadSprite("WhiteSquare.png", DrawSquareTexture);
        Sprite circleSprite = CreateOrLoadSprite("CircleSprite.png", DrawCircleTexture);
        Sprite ringSprite = CreateOrLoadSprite("RingSprite.png", DrawRingTexture);
        Sprite arrowSprite = CreateOrLoadSprite("ArrowSprite.png", DrawArrowTexture);
        TMP_FontAsset fontAsset = EnsureTmpFontAsset();

        // 1. ScriptableObjects (Ackermann turning radius & responsive steering)
        CarDataSO cityData = CreateOrUpdateCarData("CarData_CityCar.asset", CarType.CityCar, "City Car", 64f, 110f, new Vector2(0.58f, 1.04f), 5.6f, 2.5f, 9.5f, 12.5f, 170f, 0.18f, 0.93f);
        CarDataSO sportData = CreateOrUpdateCarData("CarData_Sport.asset", CarType.Sport, "Mobil Sport", 68f, 125f, new Vector2(0.62f, 1.18f), 6.8f, 2.8f, 11.5f, 13.5f, 195f, 0.28f, 0.95f);
        CarDataSO suvData = CreateOrUpdateCarData("CarData_SUV.asset", CarType.SUV, "SUV / Van VIP", 76f, 140f, new Vector2(0.70f, 1.32f), 5.0f, 2.3f, 8.0f, 11.0f, 145f, 0.16f, 0.91f);

        ShiftConfigSO shift1 = CreateOrUpdateShift("ShiftConfig_1.asset", 1, "Shift Pagi Cerah", 150f, 10f, 14f, new[] { CarType.CityCar }, 0.0f, false, 6f, 8f, 0.0f, 30f, 34f);
        ShiftConfigSO shift2 = CreateOrUpdateShift("ShiftConfig_2.asset", 2, "Shift Siang Ramai", 180f, 7f, 11f, new[] { CarType.CityCar, CarType.Sport, CarType.SUV }, 0.15f, true, 5f, 8f, 0.0f, 26f, 30f);
        ShiftConfigSO shift3 = CreateOrUpdateShift("ShiftConfig_3.asset", 3, "Shift Malam VIP Gala", 180f, 5f, 9f, new[] { CarType.CityCar, CarType.Sport, CarType.SUV }, 0.30f, true, 3.5f, 6f, 0.15f, 24f, 28f);

        UpgradeDataSO upgSpeed = CreateOrUpdateUpgrade("Upgrade_Speed.asset", UpgradeType.Speed, "UPG_SPEED", "Sepatu Lari", "Tambah kecepatan lari & sprint valet", new[] { 0.15f, 0.30f, 0.45f }, new[] { 60, 120, 200 });
        UpgradeDataSO upgHandling = CreateOrUpdateUpgrade("Upgrade_Handling.asset", UpgradeType.Handling, "UPG_HANDLING", "SIM Profesional", "Tambah grip belok & kurangi damage lecet", new[] { 0.15f, 0.30f, 0.45f }, new[] { 75, 150, 250 });
        UpgradeDataSO upgMood = CreateOrUpdateUpgrade("Upgrade_Mood.asset", UpgradeType.Mood, "UPG_MOOD", "Senyum Ramah", "Perlambat penurunan timer mood tamu", new[] { 0.12f, 0.24f, 0.35f }, new[] { 80, 160, 260 });
        UpgradeDataSO upgTip = CreateOrUpdateUpgrade("Upgrade_Tip.asset", UpgradeType.Tip, "UPG_TIP", "Pesona Valet", "Peluang dapat Critical Tip (1.5x)", new[] { 0.15f, 0.30f, 0.50f }, new[] { 100, 180, 300 });

        EconomyConfigSO ecoCfg = CreateOrUpdateEconomy("EconomyConfig.asset");

        // 2. Prefabs
        GameObject playerPrefab = CreatePlayerPrefab(circleSprite);
        GameObject cityCarGo = CreateCarPrefab("CityCar.prefab", cityData, squareSprite, arrowSprite).gameObject;
        GameObject sportCarGo = CreateCarPrefab("SportCar.prefab", sportData, squareSprite, arrowSprite).gameObject;
        GameObject suvCarGo = CreateCarPrefab("SUVCar.prefab", suvData, squareSprite, arrowSprite).gameObject;
        GameObject npcGo = CreateNpcPrefab(squareSprite).gameObject;
        GameObject guestGo = CreateGuestPrefab(circleSprite, ringSprite, squareSprite, fontAsset).gameObject;
        GameObject parkingSlotGo = CreateParkingSlotPrefab(squareSprite).gameObject;
        GameObject floatingTextGo = CreateFloatingTextPrefab(fontAsset).gameObject;

        // 3. Build MainGame.unity
        BuildMainScene(
            squareSprite, circleSprite, arrowSprite, fontAsset,
            ecoCfg,
            new[] { shift1, shift2, shift3 },
            new[] { upgSpeed, upgHandling, upgMood, upgTip },
            playerPrefab,
            new[] { cityCarGo.GetComponent<CarStateMachine>(), sportCarGo.GetComponent<CarStateMachine>(), suvCarGo.GetComponent<CarStateMachine>() },
            guestGo.GetComponent<GuestController>(),
            npcGo.GetComponent<NPCTrafficController>(),
            parkingSlotGo,
            floatingTextGo.GetComponent<FloatingTextItem>());

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return "BuildValetArena completed successfully.";
    }

    private static void EnsureFolder(string assetPath)
    {
        if (!AssetDatabase.IsValidFolder(assetPath))
        {
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
                AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static Sprite CreateOrLoadSprite(string fileName, Action<Texture2D> painter)
    {
        string path = $"{SpritesDir}/{fileName}";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            painter(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void DrawSquareTexture(Texture2D tex)
    {
        Color[] px = new Color[64 * 64];
        for (int i = 0; i < px.Length; i++) px[i] = Color.white;
        tex.SetPixels(px);
    }

    private static void DrawCircleTexture(Texture2D tex)
    {
        Color[] px = new Color[64 * 64];
        Vector2 c = new Vector2(31.5f, 31.5f);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float a = Mathf.Clamp01((30.5f - d) * 1.2f);
                px[y * 64 + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
    }

    private static void DrawRingTexture(Texture2D tex)
    {
        Color[] px = new Color[64 * 64];
        Vector2 c = new Vector2(31.5f, 31.5f);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float outer = Mathf.Clamp01((30.5f - d) * 1.5f);
                float inner = Mathf.Clamp01((d - 21.0f) * 1.5f);
                px[y * 64 + x] = new Color(1f, 1f, 1f, Mathf.Min(outer, inner));
            }
        }
        tex.SetPixels(px);
    }

    private static void DrawArrowTexture(Texture2D tex)
    {
        Color[] px = new Color[64 * 64];
        for (int y = 0; y < 64; y++)
        {
            float halfW = Mathf.Lerp(26f, 2f, y / 63f);
            for (int x = 0; x < 64; x++)
            {
                bool inside = y >= 8 && y <= 58 && Mathf.Abs(x - 31.5f) <= halfW;
                px[y * 64 + x] = inside ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(px);
    }

    private static TMP_FontAsset EnsureTmpFontAsset()
    {
        if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            string pkgDirs = Path.Combine(Directory.GetCurrentDirectory(), "Library", "PackageCache");
            if (Directory.Exists(pkgDirs))
            {
                string[] uguiDirs = Directory.GetDirectories(pkgDirs, "com.unity.ugui@*");
                if (uguiDirs.Length > 0)
                {
                    string essentialPkg = Path.Combine(uguiDirs[0], "Package Resources", "TMP Essential Resources.unitypackage");
                    if (File.Exists(essentialPkg))
                    {
                        AssetDatabase.ImportPackage(essentialPkg, false);
                        AssetDatabase.Refresh();
                    }
                }
            }
        }

        string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids != null && guids.Length > 0)
        {
            string p = AssetDatabase.GUIDToAssetPath(guids[0]);
            var found = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
            if (found != null) return found;
        }

        string assetPath = $"{UiDir}/DefaultTMPFont.asset";
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        Font osFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (osFont == null)
        {
            string[] fonts = Font.GetOSInstalledFontNames();
            if (fonts != null && fonts.Length > 0)
                osFont = Font.CreateDynamicFontFromOSFont(fonts[0], 32);
        }

        TMP_FontAsset tmpFont = TMP_FontAsset.CreateFontAsset(osFont);
        AssetDatabase.CreateAsset(tmpFont, assetPath);
        if (tmpFont.material != null)
            AssetDatabase.AddObjectToAsset(tmpFont.material, tmpFont);
        if (tmpFont.atlasTexture != null)
            AssetDatabase.AddObjectToAsset(tmpFont.atlasTexture, tmpFont);
        AssetDatabase.SaveAssets();
        return tmpFont;
    }

    private static CarDataSO CreateOrUpdateCarData(
        string fileName, CarType type, string displayName, float wPx, float hPx, Vector2 colSize,
        float maxFwd, float maxRev, float accel, float brake, float turnDeg, float baseDrift, float handDrift)
    {
        string path = $"{DataDir}/{fileName}";
        CarDataSO asset = AssetDatabase.LoadAssetAtPath<CarDataSO>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<CarDataSO>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.carType = type;
        asset.displayName = displayName;
        asset.widthPx = wPx;
        asset.heightPx = hPx;
        asset.colliderSizeWorld = colSize;
        asset.maxForwardSpeed = maxFwd;
        asset.maxReverseSpeed = maxRev;
        asset.acceleration = accel;
        asset.brakeDeceleration = brake;
        asset.turnSpeedDeg = turnDeg;
        asset.baseDriftFactor = baseDrift;
        asset.handbrakeDriftFactor = handDrift;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static ShiftConfigSO CreateOrUpdateShift(
        string fileName, int id, string name, float duration, float spMin, float spMax,
        CarType[] cars, float vipChance, bool npcActive, float npcMin, float npcMax,
        float rainPenalty, float dropPatience, float pickPatience)
    {
        string path = $"{DataDir}/{fileName}";
        ShiftConfigSO asset = AssetDatabase.LoadAssetAtPath<ShiftConfigSO>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<ShiftConfigSO>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.shiftId = id;
        asset.shiftName = name;
        asset.durationSec = duration;
        asset.rushHourRemainingSec = 35f;
        asset.spawnIntervalMin = spMin;
        asset.spawnIntervalMax = spMax;
        asset.allowedCarTypes = cars;
        asset.vipChance = vipChance;
        asset.npcTrafficActive = npcActive;
        asset.npcSpawnIntervalMin = npcMin;
        asset.npcSpawnIntervalMax = npcMax;
        asset.rainFrictionPenalty = rainPenalty;
        asset.dropOffPatienceSec = dropPatience;
        asset.pickUpPatienceSec = pickPatience;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static UpgradeDataSO CreateOrUpdateUpgrade(
        string fileName, UpgradeType type, string id, string title, string desc, float[] bonuses, int[] prices)
    {
        string path = $"{DataDir}/{fileName}";
        UpgradeDataSO asset = AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<UpgradeDataSO>();
            AssetDatabase.CreateAsset(asset, path);
        }
        asset.upgradeType = type;
        asset.upgradeId = id;
        asset.title = title;
        asset.description = desc;
        asset.levelBonuses = bonuses;
        asset.levelPrices = prices;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static EconomyConfigSO CreateOrUpdateEconomy(string fileName)
    {
        string path = $"{DataDir}/{fileName}";
        EconomyConfigSO asset = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<EconomyConfigSO>();
            AssetDatabase.CreateAsset(asset, path);
        }
        EditorUtility.SetDirty(asset);
        return asset;
    }

    private static GameObject CreatePlayerPrefab(Sprite circleSprite)
    {
        var go = new GameObject("Player");
        go.layer = LayerMask.NameToLayer("Player");

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var zeroFriction = EnsureZeroFrictionMaterial();
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.14f;
        col.sharedMaterial = zeroFriction;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(go.transform);
        visual.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.color = new Color(0.95f, 0.25f, 0.22f); // Valet vest red
        sr.sortingOrder = 16;

        // Small direction visor
        var visor = new GameObject("Visor");
        visor.transform.SetParent(visual.transform);
        visor.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        visor.transform.localScale = new Vector3(0.45f, 0.35f, 1f);
        var vsr = visor.AddComponent<SpriteRenderer>();
        vsr.sprite = circleSprite;
        vsr.color = Color.white;
        vsr.sortingOrder = 17;

        go.AddComponent<PlayerMovement>();
        go.AddComponent<PlayerInteractor>();
        go.AddComponent<PlayerVisuals>();

        string path = $"{PrefabsDir}/Player.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static CarStateMachine CreateCarPrefab(string fileName, CarDataSO data, Sprite squareSprite, Sprite arrowSprite)
    {
        var go = new GameObject(Path.GetFileNameWithoutExtension(fileName));
        go.layer = LayerMask.NameToLayer("PlayerCar");

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.mass = 30f;
        rb.linearDamping = 1.6f;
        rb.angularDamping = 8f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var solidCol = go.AddComponent<BoxCollider2D>();
        solidCol.size = data.colliderSizeWorld;

        // Child TriggerZone so Player (which ignores solid PlayerCar) can still detect IInteractable
        var triggerChild = new GameObject("InteractionTrigger");
        triggerChild.layer = LayerMask.NameToLayer("TriggerZone");
        triggerChild.transform.SetParent(go.transform);
        var trigCol = triggerChild.AddComponent<BoxCollider2D>();
        trigCol.isTrigger = true;
        trigCol.size = data.colliderSizeWorld + new Vector2(0.45f, 0.45f);

        // Body visual
        Vector2 size = data.SizeWorld;
        var body = new GameObject("Body");
        body.transform.SetParent(go.transform);
        body.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = Color.white;
        sr.sortingOrder = 20;

        // Windshield detail
        var glass = new GameObject("Windshield");
        glass.transform.SetParent(body.transform);
        glass.transform.localPosition = new Vector3(0f, 0.18f, 0f);
        glass.transform.localScale = new Vector3(0.76f, 0.28f, 1f);
        var gsr = glass.AddComponent<SpriteRenderer>();
        gsr.sprite = squareSprite;
        gsr.color = new Color(0.15f, 0.22f, 0.30f, 0.9f);
        gsr.sortingOrder = 21;

        // Hazard & Headlights & Roof Arrow
        var hazard = CreateLightChild("HazardLights", go.transform, squareSprite, new Vector3(0f, -size.y * 0.46f, 0f), new Vector2(size.x * 0.8f, 0.1f), new Color(1f, 0.72f, 0.1f));
        hazard.SetActive(false);

        var headlights = CreateLightChild("Headlights", go.transform, squareSprite, new Vector3(0f, size.y * 0.48f, 0f), new Vector2(size.x * 0.8f, 0.1f), new Color(1f, 0.98f, 0.75f));
        headlights.SetActive(false);

        var arrow = new GameObject("RoofTargetArrow");
        arrow.transform.SetParent(go.transform);
        arrow.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
        var asr = arrow.AddComponent<SpriteRenderer>();
        asr.sprite = arrowSprite;
        asr.color = new Color(1f, 0.88f, 0.12f);
        asr.sortingOrder = 40;
        arrow.SetActive(false);

        // Skid trails (persistent Material asset so prefabs never lose shader/turn magenta)
        Material skidMat = EnsureSkidMaterial();
        var trails = new TrailRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            var tGo = new GameObject($"SkidTrail_{i}");
            tGo.transform.SetParent(go.transform);
            tGo.transform.localPosition = new Vector3(i == 0 ? -size.x * 0.35f : size.x * 0.35f, -size.y * 0.35f, 0f);
            var tr = tGo.AddComponent<TrailRenderer>();
            tr.time = 0.6f;
            tr.startWidth = 0.08f;
            tr.endWidth = 0.08f;
            tr.emitting = false;
            tr.sortingOrder = 9;
            tr.startColor = new Color(0.10f, 0.10f, 0.12f, 0.65f);
            tr.endColor = new Color(0.10f, 0.10f, 0.12f, 0f);
            tr.sharedMaterial = skidMat;
            trails[i] = tr;
        }

        var seatAnchor = new GameObject("SeatAnchor").transform;
        seatAnchor.SetParent(go.transform);

        var exitAnchor = new GameObject("ExitOffsetAnchor").transform;
        exitAnchor.SetParent(go.transform);
        exitAnchor.localPosition = new Vector3(-Mathf.Max(0.74f, size.x * 0.95f), 0f, 0f);

        var sm = go.AddComponent<CarStateMachine>();
        var phys = go.AddComponent<CarPhysics2D>();
        phys.Configure(data, null, null);
        go.AddComponent<CarAutopilot>();
        go.AddComponent<CarDamageHandler>();
        var interact = go.AddComponent<CarInteraction>();
        interact.Configure(null, seatAnchor, exitAnchor, solidCol);
        var vis = go.AddComponent<CarVisuals>();
        vis.Configure(sr, hazard, headlights, arrow, trails);

        string path = $"{PrefabsDir}/{fileName}";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<CarStateMachine>();
    }

    private static Material EnsureSkidMaterial()
    {
        string matPath = $"{SpritesDir}/SkidTrailMat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, matPath);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    private static PhysicsMaterial2D EnsureZeroFrictionMaterial()
    {
        string matPath = $"{DataDir}/ZeroFrictionMat.physicsMaterial2D";
        var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(matPath);
        if (mat == null)
        {
            mat = new PhysicsMaterial2D("ZeroFrictionMat")
            {
                friction = 0f,
                bounciness = 0f
            };
            AssetDatabase.CreateAsset(mat, matPath);
            AssetDatabase.SaveAssets();
        }
        return mat;
    }

    private static GameObject CreateLightChild(string name, Transform parent, Sprite sprite, Vector3 localPos, Vector2 scale, Color col)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent);
        g.transform.localPosition = localPos;
        g.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = col;
        sr.sortingOrder = 22;
        return g;
    }

    private static NPCTrafficController CreateNpcPrefab(Sprite squareSprite)
    {
        var go = new GameObject("NPCCar");
        go.layer = LayerMask.NameToLayer("NPCCar");

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.58f, 1.04f);

        var body = new GameObject("Body");
        body.transform.SetParent(go.transform);
        body.transform.localScale = new Vector3(0.64f, 1.10f, 1f);
        var sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = new Color(0.55f, 0.62f, 0.72f);
        sr.sortingOrder = 20;

        var npc = go.AddComponent<NPCTrafficController>();

        string path = $"{PrefabsDir}/NPCCar.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<NPCTrafficController>();
    }

    private static GuestController CreateGuestPrefab(Sprite circleSprite, Sprite ringSprite, Sprite squareSprite, TMP_FontAsset font)
    {
        var go = new GameObject("Guest");
        int guestLayer = LayerMask.NameToLayer("Guest");
        if (guestLayer >= 0) go.layer = guestLayer;

        var guestCol = go.AddComponent<CircleCollider2D>();
        guestCol.radius = 0.13f;
        guestCol.sharedMaterial = EnsureZeroFrictionMaterial();
        guestCol.enabled = false;

        var body = new GameObject("Body");
        body.transform.SetParent(go.transform);
        body.transform.localScale = new Vector3(0.26f, 0.26f, 1f);
        var sr = body.AddComponent<SpriteRenderer>();
        sr.sprite = circleSprite;
        sr.color = new Color(0.95f, 0.75f, 0.55f);
        sr.sortingOrder = 14;

        var guest = go.AddComponent<GuestController>();

        // World-space bubble canvas
        var canvasGo = new GameObject("BubbleCanvas");
        canvasGo.transform.SetParent(go.transform);
        canvasGo.transform.localPosition = new Vector3(0f, 0.52f, 0f);
        canvasGo.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 45;
        var cRect = canvasGo.GetComponent<RectTransform>();
        cRect.sizeDelta = new Vector2(80f, 80f);

        var bubbleRoot = new GameObject("BubbleRoot");
        bubbleRoot.transform.SetParent(canvasGo.transform, false);
        var brRect = bubbleRoot.AddComponent<RectTransform>();
        brRect.sizeDelta = new Vector2(72f, 72f);

        var bg = CreateUiImage("IconBg", bubbleRoot.transform, circleSprite, new Vector2(52f, 52f), new Color(1f, 0.85f, 0.2f));
        var ring = CreateUiImage("TimerRing", bubbleRoot.transform, ringSprite, new Vector2(72f, 72f), Color.green);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;
        ring.fillClockwise = false;

        var label = CreateUiText("ModeLabel", bg.transform, font, "KEY", 16f, Color.black);
        var vipBadge = CreateUiImage("VipBadge", bubbleRoot.transform, squareSprite, new Vector2(26f, 14f), new Color(1f, 0.84f, 0f)).gameObject;
        vipBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 34f);
        vipBadge.SetActive(false);

        var overflowBadge = CreateUiImage("OverflowBadge", bubbleRoot.transform, circleSprite, new Vector2(20f, 20f), Color.red).gameObject;
        overflowBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(30f, 24f);
        overflowBadge.SetActive(false);

        var bubbleUi = go.AddComponent<WorldSpaceBubbleUI>();
        bubbleUi.Configure(guest, bubbleRoot, ring, bg, label, vipBadge, overflowBadge);

        string path = $"{PrefabsDir}/Guest.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<GuestController>();
    }

    private static ParkingSlot CreateParkingSlotPrefab(Sprite squareSprite)
    {
        var go = new GameObject("ParkingSlot");
        go.layer = LayerMask.NameToLayer("TriggerZone");

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.96f, 1.60f);

        var vis = new GameObject("Highlight");
        vis.transform.SetParent(go.transform);
        vis.transform.localScale = new Vector3(0.94f, 1.56f, 1f);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = new Color(1f, 1f, 1f, 0.25f);
        sr.sortingOrder = 6;

        var slot = go.AddComponent<ParkingSlot>();
        slot.Configure(false, sr);

        string path = $"{PrefabsDir}/ParkingSlot.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<ParkingSlot>();
    }

    private static FloatingTextItem CreateFloatingTextPrefab(TMP_FontAsset font)
    {
        var go = new GameObject("FloatingText");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;
        go.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 60f);

        var txt = CreateUiText("Label", go.transform, font, "+$40", 30f, Color.green);
        txt.fontStyle = FontStyles.Bold;
        var item = go.AddComponent<FloatingTextItem>();

        string path = $"{PrefabsDir}/FloatingText.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab.GetComponent<FloatingTextItem>();
    }

    private static void BuildMainScene(
        Sprite square, Sprite circle, Sprite arrow, TMP_FontAsset font,
        EconomyConfigSO ecoCfg, ShiftConfigSO[] shifts, UpgradeDataSO[] upgrades,
        GameObject playerPrefab, CarStateMachine[] carPrefabs, GuestController guestPrefab,
        NPCTrafficController npcPrefab, GameObject parkingSlotPrefabGo, FloatingTextItem floatingTextPrefab)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Reload prefab components freshly after NewScene to avoid stale native object references
        carPrefabs = new[]
        {
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/CityCar.prefab").GetComponent<CarStateMachine>(),
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/SportCar.prefab").GetComponent<CarStateMachine>(),
            AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/SUVCar.prefab").GetComponent<CarStateMachine>()
        };
        guestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Guest.prefab").GetComponent<GuestController>();
        npcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/NPCCar.prefab").GetComponent<NPCTrafficController>();
        parkingSlotPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/ParkingSlot.prefab");
        floatingTextPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/FloatingText.prefab").GetComponent<FloatingTextItem>();
        playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/Player.prefab");

        // Camera + Cinemachine 3.1.8 Brain
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(-2.45f, -0.85f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 3.2f;
        cam.backgroundColor = new Color(0.18f, 0.28f, 0.18f);
        camGo.AddComponent<AudioListener>();
        var brain = camGo.AddComponent<CinemachineBrain>();
        brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
        brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;

        // EventSystem (Input System UI)
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        var uiModule = esGo.AddComponent<InputSystemUIInputModule>();
        var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Misc/InputSystem_Actions.inputactions");
        if (inputAsset != null) uiModule.actionsAsset = inputAsset;

        // World Container + Cinemachine Confiner Polygon
        var worldRoot = new GameObject("World");
        var arenaBounds = worldRoot.AddComponent<ArenaBounds>();
        arenaBounds.SetWorldBounds(new Rect(-9.6f, -5.4f, 19.2f, 10.8f));

        var boundsGo = new GameObject("CameraBounds2D");
        boundsGo.transform.SetParent(worldRoot.transform);
        boundsGo.layer = LayerMask.NameToLayer("Ignore Raycast");
        var boundsPoly = boundsGo.AddComponent<PolygonCollider2D>();
        boundsPoly.isTrigger = true;
        boundsPoly.points = new[]
        {
            new Vector2(-9.6f, -5.4f),
            new Vector2(9.6f, -5.4f),
            new Vector2(9.6f, 5.4f),
            new Vector2(-9.6f, 5.4f)
        };

        BuildArenaVisualsAndColliders(worldRoot.transform, square, circle, out LobbyZone lobbyZone, out PickUpZone pickUpZone, out Transform npcNorth, out Transform npcSouth);
        BuildParkingLot(worldRoot.transform, square, parkingSlotPrefabGo);

        // Managers
        var mgrGo = new GameObject("Managers");
        var inputReader = mgrGo.AddComponent<GameInputReader>();
        if (inputAsset != null) inputReader.SetInputAsset(inputAsset);

        var ecoMgr = mgrGo.AddComponent<EconomyManager>();
        ecoMgr.Configure(ecoCfg, upgrades);

        var shiftMgr = mgrGo.AddComponent<ShiftManager>();
        var gameMgr = mgrGo.AddComponent<GameManager>();
        gameMgr.Configure(shifts, ecoMgr, shiftMgr, inputReader);

        mgrGo.AddComponent<AudioManager>();
        var spawner = mgrGo.AddComponent<ShiftSpawnerBridge>();
        spawner.Configure(shiftMgr, ecoMgr, inputReader, lobbyZone, pickUpZone, arenaBounds, carPrefabs, guestPrefab, npcPrefab, npcNorth, npcSouth);

        var floatSpawner = mgrGo.AddComponent<FloatingTextSpawner>();
        floatSpawner.Configure(floatingTextPrefab);

        // Player
        var player = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
        player.transform.position = new Vector3(-2.45f, -0.85f, 0f);
        player.GetComponent<PlayerMovement>().Configure(inputReader, ecoMgr);
        player.GetComponent<PlayerInteractor>().Configure(inputReader);

        // Cinemachine Virtual Camera (CM_PlayerCamera)
        var cmGo = new GameObject("CM_PlayerCamera");
        cmGo.transform.position = new Vector3(-2.45f, -0.85f, -10f);
        var vcam = cmGo.AddComponent<CinemachineCamera>();
        var lens = vcam.Lens;
        lens.OrthographicSize = 3.4f;
        vcam.Lens = lens;
        vcam.Target = new CameraTarget { TrackingTarget = player.transform };

        var composer = cmGo.AddComponent<CinemachinePositionComposer>();
        composer.CameraDistance = 10f;
        composer.Damping = new Vector3(0.06f, 0.06f, 0f);
        composer.CenterOnActivate = true;
        composer.Lookahead = new LookaheadSettings
        {
            Enabled = false,
            Time = 0f,
            Smoothing = 0f,
            IgnoreY = false
        };

        var confiner = cmGo.AddComponent<CinemachineConfiner2D>();
        confiner.BoundingShape2D = boundsPoly;
        confiner.Damping = 0f;
        confiner.OversizeWindow = new CinemachineConfiner2D.OversizeWindowSettings
        {
            Enabled = false,
            MaxWindowSize = 4.5f,
            Padding = 0f
        };
        confiner.InvalidateBoundingShapeCache();

        cmGo.AddComponent<CinemachineImpulseListener>();
        var impulseSrc = cmGo.AddComponent<CinemachineImpulseSource>();
        var camFollow = cmGo.AddComponent<CameraFollowController>();
        camFollow.Configure(vcam, composer, confiner, impulseSrc, boundsPoly);
        camFollow.SetTarget(player.transform, player.GetComponent<Rigidbody2D>());

        // UI Canvas
        BuildUICanvas(square, circle, arrow, font, cam, gameMgr, ecoMgr, mgrGo);

        EditorSceneManager.SaveScene(scene, MainScenePath);
    }

    private static void BuildArenaVisualsAndColliders(
        Transform parent, Sprite square, Sprite circle,
        out LobbyZone lobbyZone, out PickUpZone pickUpZone, out Transform npcNorth, out Transform npcSouth)
    {
        int wallLayer = LayerMask.NameToLayer("WallPillar");
        int bridgeLayer = LayerMask.NameToLayer("PedestrianBridge");
        int triggerLayer = LayerMask.NameToLayer("TriggerZone");

        // Grass Base
        CreateBoxSprite("GrassBase", parent, square, Vector2.zero, new Vector2(19.2f, 10.8f), new Color(0.42f, 0.64f, 0.34f), "Default", 0);

        // Hotel Left Building & Canopy (X: -9.6 .. -8.1)
        CreateBoxSprite("HotelBuilding", parent, square, new Vector2(-8.85f, 0f), new Vector2(1.5f, 10.8f), new Color(0.86f, 0.80f, 0.68f), "Default", 12, true, wallLayer);
        CreateBoxSprite("HotelGlassCanopy", parent, square, new Vector2(-7.50f, 0f), new Vector2(1.2f, 2.6f), new Color(0.55f, 0.85f, 0.95f, 0.45f), "Default", 30);

        // Red Carpet Drop-Off Strip (X: -8.1 .. -6.9, Y: -2.75 .. +3.25 covering all 3 FIFO slots)
        CreateBoxSprite("RedCarpet", parent, square, new Vector2(-7.50f, 0.25f), new Vector2(1.2f, 6.0f), new Color(0.76f, 0.16f, 0.18f), "Default", 5);

        // Roundabout Asphalt & Smaller Central Fountain (r=0.48 u at (-4.80, 0) so 2 cars fit comfortably side-by-side)
        CreateBoxSprite("RoundaboutAsphalt", parent, square, new Vector2(-5.20f, 0f), new Vector2(5.8f, 9.2f), new Color(0.28f, 0.30f, 0.33f), "Default", 1);
        CreateCircleSprite("FountainIsland", parent, circle, new Vector2(-4.80f, 0f), new Vector2(0.96f, 0.96f), new Color(0.38f, 0.62f, 0.34f), 6, true, wallLayer);
        CreateBoxSprite("FountainWater", parent, circle, new Vector2(-4.80f, 0f), new Vector2(0.64f, 0.64f), new Color(0.32f, 0.72f, 0.92f), "Default", 7);

        // Valet Booth & PickUp Sidewalk (X: -2.65 .. -1.95, open walkway on left side X: -2.50)
        CreateBoxSprite("ValetSidewalk", parent, square, new Vector2(-2.30f, 0.3f), new Vector2(0.70f, 4.4f), new Color(0.76f, 0.75f, 0.70f), "Default", 5);
        CreateBoxSprite("ValetBooth", parent, square, new Vector2(-2.15f, 0.85f), new Vector2(0.45f, 0.55f), new Color(0.88f, 0.72f, 0.48f), "Default", 12, true, wallLayer);

        // Main 2-Lane Road (X: -1.75 .. +1.25) + Top/Bottom Connectors
        CreateBoxSprite("MainRoad", parent, square, new Vector2(-0.25f, 0f), new Vector2(3.0f, 10.8f), new Color(0.24f, 0.26f, 0.29f), "Default", 1);
        CreateBoxSprite("RoadDivider", parent, square, new Vector2(-0.25f, 0f), new Vector2(0.08f, 10.8f), new Color(0.95f, 0.80f, 0.25f), "Default", 5);
        CreateBoxSprite("TopConnector", parent, square, new Vector2(-0.25f, 3.6f), new Vector2(7.4f, 2.0f), new Color(0.24f, 0.26f, 0.29f), "Default", 1);
        CreateBoxSprite("BottomConnector", parent, square, new Vector2(-0.25f, -3.6f), new Vector2(7.4f, 2.0f), new Color(0.24f, 0.26f, 0.29f), "Default", 1);

        // Center Pedestrian Bridge (Player & NPCCar pass, PlayerCar blocked by bollards)
        CreateBoxSprite("PedestrianBridgeVisual", parent, square, new Vector2(-0.25f, 0f), new Vector2(3.4f, 1.0f), new Color(0.82f, 0.79f, 0.72f), "Default", 6);
        CreateBoxSprite("BridgeBollardLeft", parent, square, new Vector2(-1.85f, 0f), new Vector2(0.20f, 1.05f), new Color(0.45f, 0.45f, 0.48f), "Default", 12, true, bridgeLayer);
        CreateBoxSprite("BridgeBollardRight", parent, square, new Vector2(1.35f, 0f), new Vector2(0.20f, 1.05f), new Color(0.45f, 0.45f, 0.48f), "Default", 12, true, bridgeLayer);

        // Grass Curbs flanking Bridge & sealing asphalt-to-grass boundaries flush against all roads
        Color curbGrassCol = new Color(0.38f, 0.60f, 0.30f);
        CreateBoxSprite("CurbCenterLeftTop", parent, square, new Vector2(-1.85f, 1.575f), new Vector2(0.20f, 2.05f), curbGrassCol, "Default", 6, true, wallLayer);
        CreateBoxSprite("CurbCenterLeftBot", parent, square, new Vector2(-1.85f, -1.575f), new Vector2(0.20f, 2.05f), curbGrassCol, "Default", 6, true, wallLayer);
        CreateBoxSprite("CurbCenterRightTop", parent, square, new Vector2(1.45f, 1.575f), new Vector2(0.40f, 2.05f), curbGrassCol, "Default", 6, true, wallLayer);
        CreateBoxSprite("CurbCenterRightBot", parent, square, new Vector2(1.45f, -1.575f), new Vector2(0.40f, 2.05f), curbGrassCol, "Default", 6, true, wallLayer);
        CreateBoxSprite("CurbRoundaboutTop", parent, square, new Vector2(-2.125f, 2.55f), new Vector2(0.35f, 0.10f), curbGrassCol, "Default", 6, true, wallLayer);
        CreateBoxSprite("CurbRoundaboutBot", parent, square, new Vector2(-2.125f, -2.25f), new Vector2(0.35f, 0.70f), curbGrassCol, "Default", 6, true, wallLayer);
        CreateBoxSprite("CurbTopLeft", parent, square, new Vector2(-4.925f, 4.95f), new Vector2(6.35f, 0.70f), curbGrassCol, "Default", 2, true, wallLayer);
        CreateBoxSprite("CurbBotLeft", parent, square, new Vector2(-4.925f, -4.95f), new Vector2(6.35f, 0.70f), curbGrassCol, "Default", 2, true, wallLayer);
        CreateBoxSprite("CurbTopRight", parent, square, new Vector2(5.425f, 5.10f), new Vector2(8.35f, 0.40f), curbGrassCol, "Default", 2, true, wallLayer);
        CreateBoxSprite("CurbBotRight", parent, square, new Vector2(5.425f, -5.10f), new Vector2(8.35f, 0.40f), curbGrassCol, "Default", 2, true, wallLayer);
        CreateBoxSprite("CurbTopRightCorner", parent, square, new Vector2(1.425f, 4.75f), new Vector2(0.35f, 0.30f), curbGrassCol, "Default", 2, true, wallLayer);
        CreateBoxSprite("CurbBotRightCorner", parent, square, new Vector2(1.425f, -4.75f), new Vector2(0.35f, 0.30f), curbGrassCol, "Default", 2, true, wallLayer);

        // Outer Perimeter Walls (split around MainRoad so NPCCars enter/exit freely, RoadCap blocks PlayerCar only)
        CreateBoxSprite("WallTopLeft", parent, square, new Vector2(-5.675f, 5.45f), new Vector2(7.85f, 0.30f), Color.gray, "Default", 12, true, wallLayer);
        CreateBoxSprite("WallTopRight", parent, square, new Vector2(5.425f, 5.45f), new Vector2(8.35f, 0.30f), Color.gray, "Default", 12, true, wallLayer);
        CreateBoxSprite("WallBotLeft", parent, square, new Vector2(-5.675f, -5.45f), new Vector2(7.85f, 0.30f), Color.gray, "Default", 12, true, wallLayer);
        CreateBoxSprite("WallBotRight", parent, square, new Vector2(5.425f, -5.45f), new Vector2(8.35f, 0.30f), Color.gray, "Default", 12, true, wallLayer);
        CreateBoxSprite("RoadCapNorth", parent, square, new Vector2(-0.25f, 5.45f), new Vector2(3.0f, 0.25f), new Color(0.24f, 0.26f, 0.29f, 0.05f), "Default", 1, true, bridgeLayer);
        CreateBoxSprite("RoadCapSouth", parent, square, new Vector2(-0.25f, -5.45f), new Vector2(3.0f, 0.25f), new Color(0.24f, 0.26f, 0.29f, 0.05f), "Default", 1, true, bridgeLayer);
        CreateBoxSprite("WallRight", parent, square, new Vector2(9.65f, 0f), new Vector2(0.30f, 11.2f), Color.gray, "Default", 12, true, wallLayer);

        // LobbyZone + Entry/Exit Paths + 3 FIFO DropOff Slots (Slot 0 front/middle -> Slot 2 rear/top)
        var lobbyGo = new GameObject("LobbyZone");
        lobbyGo.transform.SetParent(parent);
        lobbyZone = lobbyGo.AddComponent<LobbyZone>();

        var entryPath = CreatePath("LobbyEntryPath", lobbyGo.transform, new[]
        {
            new Vector2(-1.00f, 6.40f),
            new Vector2(-1.00f, 4.90f),
            new Vector2(-1.35f, 4.00f),
            new Vector2(-2.25f, 3.65f),
            new Vector2(-3.60f, 3.70f),
            new Vector2(-5.10f, 3.75f),
            new Vector2(-6.50f, 3.55f),
            new Vector2(-7.25f, 3.15f),
            new Vector2(-7.50f, 2.75f),
            new Vector2(-7.50f, 2.40f)
        });
        var exitPath = CreatePath("LobbyExitPath", lobbyGo.transform, new[]
        {
            new Vector2(-7.20f, -2.55f),
            new Vector2(-6.65f, -3.35f),
            new Vector2(-5.20f, -3.70f),
            new Vector2(-3.00f, -3.70f),
            new Vector2(-1.55f, -3.95f),
            new Vector2(-1.05f, -4.65f),
            new Vector2(-1.00f, -6.50f)
        });

        Transform[] dropSlots = new Transform[3];
        float[] dropYs = { -0.75f, 0.65f, 2.05f };
        for (int i = 0; i < 3; i++)
        {
            var s = new GameObject($"DropOffSlot_{i}").transform;
            s.SetParent(lobbyGo.transform);
            s.position = new Vector3(-7.50f, dropYs[i], 0f);
            dropSlots[i] = s;
        }
        var overflowPt = new GameObject("OverflowWaitPoint").transform;
        overflowPt.SetParent(lobbyGo.transform);
        overflowPt.position = new Vector3(-4.50f, 3.60f, 0f);
        lobbyZone.Configure(dropSlots, overflowPt, entryPath, exitPath);

        // PickUpZone + 4 Wait Points + Handover Trigger (centered in open lane X: -4.1 .. -2.75)
        var pickGo = new GameObject("PickUpZone");
        pickGo.transform.SetParent(parent);
        pickGo.layer = triggerLayer;
        pickGo.transform.position = new Vector3(-3.42f, 0.90f, 0f);
        var pickCol = pickGo.AddComponent<BoxCollider2D>();
        pickCol.isTrigger = true;
        pickCol.size = new Vector2(1.35f, 2.40f);
        pickUpZone = pickGo.AddComponent<PickUpZone>();

        Transform[] waitPts = new Transform[4];
        float[] waitYs = { 2.05f, 1.60f, 0.20f, -0.25f };
        for (int i = 0; i < 4; i++)
        {
            var w = new GameObject($"PickUpWait_{i}").transform;
            w.SetParent(pickGo.transform);
            w.position = new Vector3(-2.45f, waitYs[i], 0f);
            waitPts[i] = w;
        }
        var pickExit = CreatePath("PickUpExitPath", pickGo.transform, new[]
        {
            new Vector2(-3.55f, -1.60f),
            new Vector2(-3.45f, -3.05f),
            new Vector2(-2.55f, -3.65f),
            new Vector2(-1.45f, -3.90f),
            new Vector2(-1.02f, -4.65f),
            new Vector2(-1.00f, -6.50f)
        });
        pickUpZone.Configure(waitPts, pickExit);

        // NPC Lane Spawns (clear of split perimeter walls)
        npcNorth = new GameObject("NPCSpawnNorth").transform;
        npcNorth.SetParent(parent);
        npcNorth.position = new Vector3(-1.00f, 5.80f, 0f);

        npcSouth = new GameObject("NPCSpawnSouth").transform;
        npcSouth.SetParent(parent);
        npcSouth.position = new Vector3(0.50f, -5.80f, 0f);
    }

    private static void BuildParkingLot(Transform parent, Sprite square, GameObject slotPrefabGo)
    {
        int wallLayer = LayerMask.NameToLayer("WallPillar");

        // Asphalt surface (X: 1.6 .. 9.5, Y: -4.9 .. 4.9)
        CreateBoxSprite("ParkingAsphalt", parent, square, new Vector2(5.55f, 0f), new Vector2(7.9f, 9.8f), new Color(0.27f, 0.29f, 0.32f), "Default", 1);

        // Compact planter pillars flanking middle parking row (leaves wide 2.60 u aisles top & bottom)
        CreateBoxSprite("ParkingMedianLeft", parent, square, new Vector2(2.45f, 0f), new Vector2(0.55f, 1.2f), new Color(0.35f, 0.58f, 0.30f), "Default", 12, true, wallLayer);
        CreateBoxSprite("ParkingMedianRight", parent, square, new Vector2(8.65f, 0f), new Vector2(0.55f, 1.2f), new Color(0.35f, 0.58f, 0.30f), "Default", 12, true, wallLayer);

        // 16 Parking Slots: Top Row (6), Middle Row (4), Bottom Row (6)
        var slotsParent = new GameObject("ParkingSlots").transform;
        slotsParent.SetParent(parent);

        float[] rowXs = { 2.45f, 3.70f, 4.95f, 6.20f, 7.45f, 8.70f };
        for (int i = 0; i < rowXs.Length; i++)
        {
            bool bonus = (i == 0 || i == rowXs.Length - 1);
            SpawnSlot(slotsParent, slotPrefabGo, new Vector3(rowXs[i], 4.10f, 0f), 180f, bonus, $"Slot_Top_{i}");
        }

        float[] midXs = { 3.70f, 4.95f, 6.20f, 7.45f };
        for (int i = 0; i < midXs.Length; i++)
        {
            SpawnSlot(slotsParent, slotPrefabGo, new Vector3(midXs[i], 0.0f, 0f), 0f, false, $"Slot_Mid_{i}");
        }

        for (int i = 0; i < rowXs.Length; i++)
        {
            bool bonus = (i == 0 || i == rowXs.Length - 1);
            SpawnSlot(slotsParent, slotPrefabGo, new Vector3(rowXs[i], -4.10f, 0f), 0f, bonus, $"Slot_Bot_{i}");
        }
    }

    private static void SpawnSlot(Transform parent, GameObject prefabGo, Vector3 pos, float rotZ, bool isBonus, string name)
    {
        var slotGo = PrefabUtility.InstantiatePrefab(prefabGo, parent) as GameObject;
        var slot = slotGo.GetComponent<ParkingSlot>();
        slot.name = name;
        slot.transform.position = pos;
        slot.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
        slot.Configure(isBonus, slot.GetComponentInChildren<SpriteRenderer>());
    }

    private static GameObject CreateBoxSprite(
        string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color,
        string sortingLayer, int order, bool addCollider = false, int layer = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        if (layer > 0) go.layer = layer;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingLayerName = sortingLayer;
        sr.sortingOrder = order;

        if (addCollider)
            go.AddComponent<BoxCollider2D>();

        return go;
    }

    private static GameObject CreateCircleSprite(
        string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color,
        int order, bool addCollider = false, int layer = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        if (layer > 0) go.layer = layer;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;

        if (addCollider)
        {
            var cc = go.AddComponent<CircleCollider2D>();
            cc.radius = 0.5f;
        }

        return go;
    }

    private static WaypointPath CreatePath(string name, Transform parent, Vector2[] pts)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        var path = go.AddComponent<WaypointPath>();
        Transform[] trs = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            var p = new GameObject($"WP_{i}").transform;
            p.SetParent(go.transform);
            p.position = pts[i];
            trs[i] = p;
        }
        path.SetWaypoints(trs);
        return path;
    }

    private static void BuildUICanvas(
        Sprite square, Sprite circle, Sprite arrow, TMP_FontAsset font, Camera cam,
        GameManager gm, EconomyManager eco, GameObject mgrGo)
    {
        var canvasGo = new GameObject("MainCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        // Rain Tint Overlay
        var rainOverlay = CreatePanel("RainTintOverlay", canvasGo.transform, square, new Color(0.15f, 0.28f, 0.52f, 0.16f));
        rainOverlay.GetComponent<Image>().raycastTarget = false;
        rainOverlay.SetActive(false);
        var rainCtrl = mgrGo.AddComponent<RainOverlayController>();
        rainCtrl.Configure(null, rainOverlay);

        // Offscreen Indicators Container
        var offscreenContainer = new GameObject("OffscreenIndicators");
        offscreenContainer.transform.SetParent(canvasGo.transform, false);
        var offRect = offscreenContainer.AddComponent<RectTransform>();
        offRect.anchorMin = Vector2.zero;
        offRect.anchorMax = Vector2.one;
        offRect.sizeDelta = Vector2.zero;
        var offMarkerPrefab = CreateUiImage("OffscreenMarkerPrefab", offscreenContainer.transform, arrow, new Vector2(36f, 36f), Color.yellow);
        offMarkerPrefab.gameObject.SetActive(false);
        var offUi = canvasGo.AddComponent<OffscreenIndicatorUI>();
        offUi.Configure(cam, offRect, offMarkerPrefab);

        // HUD Panel
        var hudRoot = new GameObject("HUDPanel");
        hudRoot.transform.SetParent(canvasGo.transform, false);
        var hudRect = hudRoot.AddComponent<RectTransform>();
        hudRect.anchorMin = Vector2.zero;
        hudRect.anchorMax = Vector2.one;
        hudRect.sizeDelta = Vector2.zero;

        var topBar = CreateUiImage("TopBar", hudRoot.transform, square, new Vector2(1860f, 84f), new Color(0.08f, 0.10f, 0.14f, 0.78f));
        topBar.rectTransform.anchorMin = new Vector2(0.5f, 1f);
        topBar.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        topBar.rectTransform.anchoredPosition = new Vector2(0f, -54f);

        Image[] stars = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            stars[i] = CreateUiImage($"Star_{i}", topBar.transform, circle, new Vector2(38f, 38f), new Color(1f, 0.82f, 0.12f));
            stars[i].rectTransform.anchoredPosition = new Vector2(-820f + i * 48f, 0f);
        }

        var moneyText = CreateUiText("MoneyText", topBar.transform, font, "$0", 34f, new Color(0.4f, 0.95f, 0.5f));
        moneyText.rectTransform.anchoredPosition = new Vector2(-460f, 0f);
        moneyText.rectTransform.sizeDelta = new Vector2(220f, 60f);

        var shiftText = CreateUiText("ShiftNameText", topBar.transform, font, "Shift 1", 28f, Color.white);
        shiftText.rectTransform.anchoredPosition = new Vector2(0f, 0f);
        shiftText.rectTransform.sizeDelta = new Vector2(450f, 60f);

        var timerText = CreateUiText("TimerText", topBar.transform, font, "02:30", 36f, Color.white);
        timerText.rectTransform.anchoredPosition = new Vector2(760f, 0f);
        timerText.rectTransform.sizeDelta = new Vector2(200f, 60f);

        var rushBadge = CreateUiImage("RushHourBadge", hudRoot.transform, square, new Vector2(240f, 44f), new Color(0.92f, 0.25f, 0.18f, 0.9f)).gameObject;
        rushBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 420f);
        CreateUiText("RushText", rushBadge.transform, font, "RUSH HOUR!", 22f, Color.white);
        rushBadge.SetActive(false);

        var overflowBadge = CreateUiImage("LobbyOverflowBadge", hudRoot.transform, square, new Vector2(320f, 44f), new Color(0.95f, 0.45f, 0.12f, 0.9f)).gameObject;
        overflowBadge.GetComponent<RectTransform>().anchoredPosition = new Vector2(-560f, 420f);
        CreateUiText("OverflowText", overflowBadge.transform, font, "LOBI PENUH! (1.5x)", 20f, Color.white);
        overflowBadge.SetActive(false);

        var promptRoot = CreateUiImage("InteractPrompt", hudRoot.transform, square, new Vector2(340f, 54f), new Color(0.1f, 0.1f, 0.12f, 0.82f)).gameObject;
        promptRoot.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -430f);
        var promptText = CreateUiText("PromptText", promptRoot.transform, font, "[E] Ambil Kunci", 24f, Color.yellow);
        promptText.rectTransform.sizeDelta = new Vector2(320f, 50f);
        promptRoot.SetActive(false);

        var hudCtrl = canvasGo.AddComponent<HUDController>();
        hudCtrl.Configure(hudRoot, stars, moneyText, timerText, shiftText, rushBadge, overflowBadge, promptRoot, promptText);
        hudRoot.SetActive(false);

        // MainMenu, ShiftIntro, Pause, GameOver, Victory
        var mainMenu = CreatePanel("MainMenuPanel", canvasGo.transform, square, new Color(0.08f, 0.12f, 0.18f, 0.92f));
        CreateUiText("Title", mainMenu.transform, font, "VALET NGEBUT", 72f, new Color(1f, 0.85f, 0.2f)).rectTransform.anchoredPosition = new Vector2(0f, 140f);
        CreateUiText("Sub", mainMenu.transform, font, "Grand Megah Hotel - Parkir Cepat & Tepat!", 28f, Color.white).rectTransform.anchoredPosition = new Vector2(0f, 50f);
        var startBtn = CreateUiButton("StartButton", mainMenu.transform, square, font, "MULAI SHIFT", new Vector2(0f, -80f), new Vector2(320f, 80f), new Color(0.22f, 0.72f, 0.34f));

        var introPanel = CreatePanel("ShiftIntroPanel", canvasGo.transform, square, new Color(0.05f, 0.08f, 0.12f, 0.78f));
        var introText = CreateUiText("IntroText", introPanel.transform, font, "SHIFT 1", 56f, Color.yellow);
        introText.rectTransform.sizeDelta = new Vector2(900f, 300f);
        introPanel.SetActive(false);

        var pausePanel = CreatePanel("PausePanel", canvasGo.transform, square, new Color(0.05f, 0.06f, 0.10f, 0.85f));
        CreateUiText("PauseTitle", pausePanel.transform, font, "JEDA", 56f, Color.white).rectTransform.anchoredPosition = new Vector2(0f, 120f);
        var resumeBtn = CreateUiButton("ResumeButton", pausePanel.transform, square, font, "LANJUT", new Vector2(0f, 0f), new Vector2(280f, 70f), new Color(0.22f, 0.72f, 0.34f));
        var pauseMenuBtn = CreateUiButton("MenuButton", pausePanel.transform, square, font, "MENU UTAMA", new Vector2(0f, -95f), new Vector2(280f, 70f), new Color(0.65f, 0.25f, 0.25f));
        pausePanel.SetActive(false);

        var gameOverPanel = CreatePanel("GameOverPanel", canvasGo.transform, square, new Color(0.18f, 0.05f, 0.05f, 0.92f));
        CreateUiText("GameOverTitle", gameOverPanel.transform, font, "DIPECAT! (0 BINTANG)", 56f, new Color(1f, 0.35f, 0.3f)).rectTransform.anchoredPosition = new Vector2(0f, 100f);
        var retryBtn = CreateUiButton("RetryButton", gameOverPanel.transform, square, font, "COBA LAGI", new Vector2(0f, -60f), new Vector2(300f, 75f), new Color(0.22f, 0.72f, 0.34f));
        gameOverPanel.SetActive(false);

        var victoryPanel = CreatePanel("VictoryPanel", canvasGo.transform, square, new Color(0.08f, 0.20f, 0.14f, 0.92f));
        CreateUiText("VictoryTitle", victoryPanel.transform, font, "SELAMAT! KARYAWAN TETAP!", 54f, new Color(1f, 0.88f, 0.2f)).rectTransform.anchoredPosition = new Vector2(0f, 100f);
        var playAgainBtn = CreateUiButton("PlayAgainButton", victoryPanel.transform, square, font, "MAIN LAGI", new Vector2(0f, -60f), new Vector2(300f, 75f), new Color(0.22f, 0.72f, 0.34f));
        victoryPanel.SetActive(false);

        var outcomeUi = canvasGo.AddComponent<PauseAndOutcomeUI>();
        outcomeUi.Configure(mainMenu, introPanel, introText, pausePanel, gameOverPanel, victoryPanel, startBtn, resumeBtn, pauseMenuBtn, retryBtn, playAgainBtn, gm);

        // Shift Summary Panel
        var summaryPanel = CreatePanel("ShiftSummaryPanel", canvasGo.transform, square, new Color(0.08f, 0.11f, 0.16f, 0.92f));
        var sumTitle = CreateUiText("SummaryTitle", summaryPanel.transform, font, "Shift Selesai!", 48f, Color.yellow);
        sumTitle.rectTransform.anchoredPosition = new Vector2(0f, 220f);
        sumTitle.rectTransform.sizeDelta = new Vector2(800f, 80f);
        var sumStats = CreateUiText("SummaryStats", summaryPanel.transform, font, "", 30f, Color.white);
        sumStats.rectTransform.anchoredPosition = new Vector2(0f, 20f);
        sumStats.rectTransform.sizeDelta = new Vector2(900f, 320f);
        var sumContBtn = CreateUiButton("ContinueButton", summaryPanel.transform, square, font, "TOKO UPGRADE", new Vector2(0f, -210f), new Vector2(340f, 75f), new Color(0.22f, 0.68f, 0.92f));
        var summaryUi = canvasGo.AddComponent<ShiftSummaryUI>();
        summaryUi.Configure(summaryPanel, sumTitle, sumStats, sumContBtn, gm, eco);
        summaryPanel.SetActive(false);

        // Upgrade Shop Panel
        var shopPanel = CreatePanel("UpgradeShopPanel", canvasGo.transform, square, new Color(0.08f, 0.11f, 0.16f, 0.95f));
        CreateUiText("ShopTitle", shopPanel.transform, font, "TOKO UPGRADE VALET", 46f, Color.yellow).rectTransform.anchoredPosition = new Vector2(0f, 360f);
        var balanceTxt = CreateUiText("BalanceText", shopPanel.transform, font, "Saldo: $0", 34f, new Color(0.4f, 0.95f, 0.5f));
        balanceTxt.rectTransform.anchoredPosition = new Vector2(0f, 290f);
        balanceTxt.rectTransform.sizeDelta = new Vector2(400f, 60f);

        UpgradeCardUI[] cards = new UpgradeCardUI[4];
        for (int i = 0; i < 4; i++)
        {
            var cardImg = CreateUiImage($"UpgradeCard_{i}", shopPanel.transform, square, new Vector2(380f, 380f), new Color(0.15f, 0.19f, 0.26f));
            cardImg.rectTransform.anchoredPosition = new Vector2(-630f + i * 420f, 20f);

            var cTitle = CreateUiText("Title", cardImg.transform, font, "Upgrade", 28f, Color.yellow);
            cTitle.rectTransform.anchoredPosition = new Vector2(0f, 130f);
            cTitle.rectTransform.sizeDelta = new Vector2(340f, 50f);

            var cDesc = CreateUiText("Desc", cardImg.transform, font, "Description", 20f, Color.white);
            cDesc.rectTransform.anchoredPosition = new Vector2(0f, 35f);
            cDesc.rectTransform.sizeDelta = new Vector2(330f, 110f);

            var cLv = CreateUiText("Level", cardImg.transform, font, "Lv 0/3", 24f, new Color(0.6f, 0.85f, 1f));
            cLv.rectTransform.anchoredPosition = new Vector2(0f, -55f);
            cLv.rectTransform.sizeDelta = new Vector2(240f, 40f);

            var buyBtn = CreateUiButton("BuyBtn", cardImg.transform, square, font, "$60", new Vector2(0f, -125f), new Vector2(240f, 62f), new Color(0.22f, 0.72f, 0.34f));
            var priceTxt = buyBtn.GetComponentInChildren<TextMeshProUGUI>();

            var cardComp = cardImg.gameObject.AddComponent<UpgradeCardUI>();
            cardComp.Configure(cTitle, cDesc, cLv, priceTxt, buyBtn);
            cards[i] = cardComp;
        }

        var nextShiftBtn = CreateUiButton("NextShiftButton", shopPanel.transform, square, font, "LANJUT SHIFT BERIKUTNYA", new Vector2(0f, -320f), new Vector2(460f, 80f), new Color(0.22f, 0.68f, 0.92f));
        var shopUi = canvasGo.AddComponent<UpgradeShopUI>();
        shopUi.Configure(shopPanel, balanceTxt, cards, nextShiftBtn, gm, eco);
        shopPanel.SetActive(false);
    }

    private static GameObject CreatePanel(string name, Transform parent, Sprite sprite, Color bgColor)
    {
        var img = CreateUiImage(name, parent, sprite, Vector2.zero, bgColor);
        img.rectTransform.anchorMin = Vector2.zero;
        img.rectTransform.anchorMax = Vector2.one;
        img.rectTransform.sizeDelta = Vector2.zero;
        return img.gameObject;
    }

    private static Image CreateUiImage(string name, Transform parent, Sprite sprite, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI CreateUiText(string name, Transform parent, TMP_FontAsset font, string text, float fontSize, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(700f, 100f);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    private static Button CreateUiButton(string name, Transform parent, Sprite sprite, TMP_FontAsset font, string label, Vector2 anchoredPos, Vector2 size, Color color)
    {
        var img = CreateUiImage(name, parent, sprite, size, color);
        img.rectTransform.anchoredPosition = anchoredPos;
        var btn = img.gameObject.AddComponent<Button>();
        var txt = CreateUiText("Label", img.transform, font, label, 26f, Color.white);
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.sizeDelta = Vector2.zero;
        return btn;
    }
}
