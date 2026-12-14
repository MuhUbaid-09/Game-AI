using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.UI;

namespace ValetNgebut.Editor
{
    public static class ApplyWaveEconomyAssetsAndScene
    {
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("ValetNgebut/Apply Endless Wave & $1-$2 Economy Setup")]
        public static void ApplyAll()
        {
            UpdateDataAssets();
            UpdateMainSceneShopUINonDestructive();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ApplyWaveEconomyAssetsAndScene] Wave & Economy assets and MainGame.unity Shop UI updated cleanly.");
        }

        [MenuItem("ValetNgebut/Revert ParkingSlot Colliders & Fix PickUpZone")]
        public static void RevertParkingSlotCollidersAndFixPickUpZone()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            bool needOpen = !activeScene.IsValid() || activeScene.path != MainScenePath;
            Scene scene = needOpen
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : activeScene;

            int revertedCount = 0;
            var slots = Object.FindObjectsByType<ValetNgebut.World.ParkingSlot>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var slot in slots)
            {
                var box = slot.GetComponent<BoxCollider2D>();
                if (box == null) continue;
                if (!PrefabUtility.IsPartOfPrefabInstance(box)) continue;

                var so = new SerializedObject(box);
                var offsetProp = so.FindProperty("m_Offset");
                var sizeProp = so.FindProperty("m_Size");

                bool changed = false;
                if (offsetProp != null && offsetProp.prefabOverride)
                {
                    PrefabUtility.RevertPropertyOverride(offsetProp, InteractionMode.AutomatedAction);
                    changed = true;
                }
                if (sizeProp != null && sizeProp.prefabOverride)
                {
                    PrefabUtility.RevertPropertyOverride(sizeProp, InteractionMode.AutomatedAction);
                    changed = true;
                }
                if (changed)
                {
                    EditorUtility.SetDirty(box);
                    revertedCount++;
                }
            }

            var pickUpZone = Object.FindFirstObjectByType<ValetNgebut.World.PickUpZone>(FindObjectsInactive.Include);
            if (pickUpZone != null)
            {
                var box = pickUpZone.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.offset = new Vector2(-0.35f, -1.85f);
                    box.size = new Vector2(3.4f, 3.0f);
                    EditorUtility.SetDirty(box);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ApplyWaveEconomyAssetsAndScene] Reverted {revertedCount} ParkingSlot BoxCollider2D overrides to original prefab & updated PickUpZone bounds.");
        }

        [MenuItem("ValetNgebut/Apply Vehicle Scale, Spawn Pacing & PickUp Exit Spline")]
        public static void ApplyScalePacingAndPickUpSpline()
        {
            UpdateDataAssets();

            string[] carPrefabPaths =
            {
                "Assets/Prefabs/CityCar.prefab",
                "Assets/Prefabs/SportCar.prefab",
                "Assets/Prefabs/SUVCar.prefab",
                "Assets/Prefabs/NPCCar.prefab"
            };
            foreach (string path in carPrefabPaths)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                root.transform.localScale = new Vector3(0.86f, 0.86f, 1f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            Scene activeScene = SceneManager.GetActiveScene();
            bool needOpen = !activeScene.IsValid() || activeScene.path != MainScenePath;
            Scene scene = needOpen
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : activeScene;

            var pickUpZone = Object.FindFirstObjectByType<ValetNgebut.World.PickUpZone>(FindObjectsInactive.Include);
            if (pickUpZone != null && pickUpZone.ExitPath != null)
            {
                var exitPath = pickUpZone.ExitPath;
                var pathTf = exitPath.transform;
                for (int i = pathTf.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(pathTf.GetChild(i).gameObject);

                Vector2[] worldPts =
                {
                    new Vector2(-3.65f, 1.75f),
                    new Vector2(-3.00f, 1.15f),
                    new Vector2(-2.90f, 0.35f),
                    new Vector2(-3.25f, -0.45f),
                    new Vector2(-4.05f, -0.95f),
                    new Vector2(-4.85f, -1.60f),
                    new Vector2(-5.15f, -2.55f),
                    new Vector2(-4.50f, -3.35f),
                    new Vector2(-2.77f, -3.44f),
                    new Vector2(-1.17f, -3.57f),
                    new Vector2(-0.40f, -4.20f),
                    new Vector2(-0.37f, -6.50f)
                };

                var wps = new Transform[worldPts.Length];
                for (int i = 0; i < worldPts.Length; i++)
                {
                    var wpGo = new GameObject($"WP_{i}");
                    wpGo.transform.SetParent(pathTf, false);
                    wpGo.transform.position = worldPts[i];
                    wps[i] = wpGo.transform;
                }
                exitPath.SetWaypoints(wps);
                EditorUtility.SetDirty(exitPath);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ApplyWaveEconomyAssetsAndScene] Updated car prefab scales (0.86), spawn pacing, and PickUpExitPath roundabout spline.");
        }

        [MenuItem("ValetNgebut/Attach PrefabRowAligner to All Parking Parents")]
        public static void AttachAlignerToAllParkingParents()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            bool needOpen = !activeScene.IsValid() || activeScene.path != MainScenePath;
            Scene scene = needOpen
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : activeScene;

            var parkingRoot = GameObject.Find("World/ParkingSlots");
            if (parkingRoot == null)
            {
                Debug.LogError("[ApplyWaveEconomyAssetsAndScene] Could not find World/ParkingSlots in MainGame.unity.");
                return;
            }

            var slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ParkingSlot.prefab");
            int attachedCount = 0;

            for (int i = 0; i < parkingRoot.transform.childCount; i++)
            {
                Transform parentTf = parkingRoot.transform.GetChild(i);
                if (parentTf == null) continue;

                var aligner = parentTf.GetComponent<ValetNgebut.World.PrefabRowAligner>();
                if (aligner == null)
                    aligner = parentTf.gameObject.AddComponent<ValetNgebut.World.PrefabRowAligner>();

                aligner.prefab = slotPrefab;
                int childCount = parentTf.childCount;
                aligner.totalCount = Mathf.Max(1, childCount);
                aligner.alignFrom = ValetNgebut.World.RowAlignment.Center;
                aligner.namePrefix = $"Slot_{parentTf.name}_";

                if (childCount > 0)
                {
                    Vector3 minPos = parentTf.GetChild(0).localPosition;
                    Vector3 maxPos = minPos;
                    Vector3 sumPos = Vector3.zero;
                    for (int c = 0; c < childCount; c++)
                    {
                        Vector3 lp = parentTf.GetChild(c).localPosition;
                        sumPos += lp;
                        minPos = Vector3.Min(minPos, lp);
                        maxPos = Vector3.Max(maxPos, lp);
                    }

                    Vector3 centerPos = sumPos / childCount;
                    aligner.positionOffset = new Vector2(centerPos.x, centerPos.y);
                    aligner.rotationZ = parentTf.GetChild(0).localEulerAngles.z;

                    float spanX = maxPos.x - minPos.x;
                    float spanY = maxPos.y - minPos.y;
                    aligner.axis = spanX >= spanY ? ValetNgebut.World.RowAxis.Horizontal : ValetNgebut.World.RowAxis.Vertical;
                    float span = aligner.axis == ValetNgebut.World.RowAxis.Horizontal ? spanX : spanY;
                    aligner.spacing = childCount > 1 ? Mathf.Max(0.5f, span / (childCount - 1)) : 0.70f;
                }

                EditorUtility.SetDirty(aligner);
                attachedCount++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ApplyWaveEconomyAssetsAndScene] Attached PrefabRowAligner to {attachedCount} parking parent folders.");
        }

        [MenuItem("ValetNgebut/Add MainMenu Exit Button")]
        public static void AddMainMenuExitButton()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            bool needOpen = !activeScene.IsValid() || activeScene.path != MainScenePath;
            Scene scene = needOpen
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : activeScene;

            var pauseUi = Object.FindFirstObjectByType<PauseAndOutcomeUI>(FindObjectsInactive.Include);
            if (pauseUi == null)
            {
                Debug.LogError("[ApplyWaveEconomyAssetsAndScene] PauseAndOutcomeUI not found in MainGame.unity.");
                return;
            }

            var so = new SerializedObject(pauseUi);
            var startBtn = so.FindProperty("startGameButton")?.objectReferenceValue as Button;
            if (startBtn == null)
            {
                Debug.LogError("[ApplyWaveEconomyAssetsAndScene] startGameButton not found on PauseAndOutcomeUI.");
                return;
            }

            var startRt = startBtn.GetComponent<RectTransform>();
            float btnY = startRt.anchoredPosition.y;
            startRt.anchoredPosition = new Vector2(-155f, btnY);
            startRt.sizeDelta = new Vector2(280f, 80f);
            EditorUtility.SetDirty(startRt);

            Transform parentTf = startBtn.transform.parent;
            Transform existingExitTf = parentTf.Find("ExitGameButton");
            Button exitBtn;

            if (existingExitTf == null)
            {
                GameObject exitGo = Object.Instantiate(startBtn.gameObject, parentTf, false);
                exitGo.name = "ExitGameButton";
                exitBtn = exitGo.GetComponent<Button>();

                var exitImg = exitGo.GetComponent<Image>();
                var crimsonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/UI/Frames/UI_Button_Crimson.png");
                if (exitImg != null && crimsonSprite != null)
                    exitImg.sprite = crimsonSprite;

                if (exitGo.GetComponent<UIInteractiveButton>() == null)
                    exitGo.AddComponent<UIInteractiveButton>();

                var label = exitGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = "KELUAR";
            }
            else
            {
                exitBtn = existingExitTf.GetComponent<Button>();
            }

            var exitRt = exitBtn.GetComponent<RectTransform>();
            exitRt.anchoredPosition = new Vector2(155f, btnY);
            exitRt.sizeDelta = new Vector2(280f, 80f);
            EditorUtility.SetDirty(exitRt);

            pauseUi.ConfigureExitButton(exitBtn);
            EditorUtility.SetDirty(pauseUi);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[ApplyWaveEconomyAssetsAndScene] Added & wired ExitGameButton on MainMenuPanel.");
        }

        public static void UpdateDataAssets()
        {
            // 1. EconomyConfig.asset
            var eco = AssetDatabase.LoadAssetAtPath<EconomyConfigSO>("Assets/Data/EconomyConfig.asset");
            if (eco != null)
            {
                eco.baseDropOffNormal = 3;
                eco.baseDropOffVip = 6;
                eco.bonusSlotMultiplier = 1.5f;
                eco.basePickUpNormal = 7;
                eco.basePickUpVip = 14;
                eco.critMultiplier = 1.5f;
                eco.starRepairBasePrice = 18;
                eco.starRepairPriceStep = 8;
                eco.starMinMultipliers = new[] { 0f, 0.50f, 0.65f, 0.80f, 0.90f, 1.00f };
                eco.starMaxMultipliers = new[] { 0f, 0.65f, 0.80f, 0.95f, 1.10f, 1.25f };
                EditorUtility.SetDirty(eco);
            }

            // 1b. CarData reverse speed polish
            UpdateCarReverseSpeed("Assets/Data/CarData_CityCar.asset", 3.2f);
            UpdateCarReverseSpeed("Assets/Data/CarData_Sport.asset", 3.6f);
            UpdateCarReverseSpeed("Assets/Data/CarData_SUV.asset", 2.9f);

            // 2. ShiftConfig_1..3.asset (Waves 1..3 presets)
            var s1 = AssetDatabase.LoadAssetAtPath<ShiftConfigSO>("Assets/Data/ShiftConfig_1.asset");
            if (s1 != null)
            {
                s1.shiftId = 1;
                s1.shiftName = "Pagi Cerah";
                s1.totalGuests = 5;
                s1.rushHourTriggerRatio = 0.35f;
                s1.spawnIntervalMin = 14f;
                s1.spawnIntervalMax = 18f;
                s1.allowedCarTypes = new[] { CarType.CityCar, CarType.Sport };
                s1.allowedCarWeights = new[] { 0.80f, 0.20f };
                s1.vipChance = 0f;
                s1.parkedDurationMin = 28f;
                s1.parkedDurationMax = 46f;
                s1.dropOffPatienceSec = 30f;
                s1.pickUpPatienceSec = 34f;
                s1.npcTrafficActive = true;
                s1.npcSpawnIntervalMin = 10f;
                s1.npcSpawnIntervalMax = 13f;
                s1.npcSpeedMin = 2.0f;
                s1.npcSpeedMax = 2.5f;
                s1.rainFrictionPenalty = 0f;
                EditorUtility.SetDirty(s1);
            }

            var s2 = AssetDatabase.LoadAssetAtPath<ShiftConfigSO>("Assets/Data/ShiftConfig_2.asset");
            if (s2 != null)
            {
                s2.shiftId = 2;
                s2.shiftName = "Siang Ramai";
                s2.totalGuests = 7;
                s2.rushHourTriggerRatio = 0.35f;
                s2.spawnIntervalMin = 12f;
                s2.spawnIntervalMax = 16f;
                s2.allowedCarTypes = new[] { CarType.CityCar, CarType.Sport, CarType.SUV };
                s2.allowedCarWeights = new[] { 0.50f, 0.30f, 0.20f };
                s2.vipChance = 0.15f;
                s2.parkedDurationMin = 24f;
                s2.parkedDurationMax = 40f;
                s2.dropOffPatienceSec = 27f;
                s2.pickUpPatienceSec = 31f;
                s2.npcTrafficActive = true;
                s2.npcSpawnIntervalMin = 7.5f;
                s2.npcSpawnIntervalMax = 10.5f;
                s2.npcSpeedMin = 2.2f;
                s2.npcSpeedMax = 2.8f;
                s2.rainFrictionPenalty = 0f;
                EditorUtility.SetDirty(s2);
            }

            var s3 = AssetDatabase.LoadAssetAtPath<ShiftConfigSO>("Assets/Data/ShiftConfig_3.asset");
            if (s3 != null)
            {
                s3.shiftId = 3;
                s3.shiftName = "Malam Hujan & VIP";
                s3.totalGuests = 9;
                s3.rushHourTriggerRatio = 0.35f;
                s3.spawnIntervalMin = 10.5f;
                s3.spawnIntervalMax = 14.5f;
                s3.allowedCarTypes = new[] { CarType.CityCar, CarType.Sport, CarType.SUV };
                s3.allowedCarWeights = new[] { 0.30f, 0.35f, 0.35f };
                s3.vipChance = 0.25f;
                s3.parkedDurationMin = 20f;
                s3.parkedDurationMax = 34f;
                s3.dropOffPatienceSec = 24f;
                s3.pickUpPatienceSec = 28f;
                s3.npcTrafficActive = true;
                s3.npcSpawnIntervalMin = 5.5f;
                s3.npcSpawnIntervalMax = 8.5f;
                s3.npcSpeedMin = 2.4f;
                s3.npcSpeedMax = 3.0f;
                s3.rainFrictionPenalty = 0.12f;
                EditorUtility.SetDirty(s3);
            }

            // 3. Upgrade_*.asset (preserve custom icons!)
            UpdateUpgradeAsset(
                "Assets/Data/Upgrade_Speed.asset",
                "Sepatu & Turbo Valet",
                "Tambah kecepatan lari valet (+12%/lv) & akselerasi mobil (+6%/lv)",
                new[] { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f },
                new[] { 12, 26, 46, 72, 105 });

            UpdateUpgradeAsset(
                "Assets/Data/Upgrade_Handling.asset",
                "SIM & Ban Balap",
                "Belok lebih tajam, tahan slip hujan & kurangi damage lecet",
                new[] { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f },
                new[] { 14, 30, 52, 80, 115 });

            UpdateUpgradeAsset(
                "Assets/Data/Upgrade_Mood.asset",
                "Senyum Ramah",
                "Perlambat penurunan timer kesabaran tamu",
                new[] { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f },
                new[] { 14, 30, 54, 84, 120 });

            UpdateUpgradeAsset(
                "Assets/Data/Upgrade_Tip.asset",
                "Pesona Valet",
                "Bonus tip pasti di Drop-Off & Pick-Up + peluang Crit 1.5x",
                new[] { 0.25f, 0.50f, 0.75f, 1.00f, 1.30f },
                new[] { 15, 32, 58, 90, 130 });
        }

        private static void UpdateCarReverseSpeed(string path, float reverseSpeed)
        {
            var data = AssetDatabase.LoadAssetAtPath<CarDataSO>(path);
            if (data == null) return;
            data.maxReverseSpeed = reverseSpeed;
            EditorUtility.SetDirty(data);
        }

        private static void UpdateUpgradeAsset(string path, string title, string desc, float[] bonuses, int[] prices)
        {
            var upg = AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(path);
            if (upg == null) return;
            upg.title = title;
            upg.description = desc;
            upg.levelBonuses = bonuses;
            upg.levelPrices = prices;
            EditorUtility.SetDirty(upg);
        }

        public static void UpdateMainSceneShopUINonDestructive()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            bool needOpen = !activeScene.IsValid() || activeScene.path != MainScenePath;
            Scene scene = needOpen
                ? EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single)
                : activeScene;

            var shopUi = Object.FindFirstObjectByType<UpgradeShopUI>(FindObjectsInactive.Include);
            if (shopUi == null)
            {
                Debug.LogWarning("[ApplyWaveEconomyAssetsAndScene] UpgradeShopUI not found in MainGame.unity.");
                return;
            }

            // 1. Expand each UpgradeCardUI to 5 cleanly spaced pips
            var progTrackSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/UI/Frames/UI_Progress_Track.png");
            var progFillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/UI/Frames/UI_Progress_Fill.png");
            var cards = shopUi.GetComponentsInChildren<UpgradeCardUI>(true);
            foreach (var card in cards)
            {
                EnsureFiveCardPips(card, progTrackSprite, progFillSprite);
            }

            // 2. Clean up any misplaced StarRepair objects anywhere under MainCanvas outside ShopContainer
            Transform shopContainer = shopUi.transform.Find("UpgradeShopPanel/ShopContainer");
            if (shopContainer == null)
            {
                var soShop = new SerializedObject(shopUi);
                var panelRootObj = soShop.FindProperty("panelRoot")?.objectReferenceValue as GameObject;
                if (panelRootObj != null)
                {
                    shopContainer = panelRootObj.transform.Find("ShopContainer") ?? panelRootObj.transform;
                }
            }
            if (shopContainer == null)
            {
                Debug.LogError("[ApplyWaveEconomyAssetsAndScene] Could not locate UpgradeShopPanel/ShopContainer.");
                return;
            }

            foreach (var tf in shopUi.GetComponentsInChildren<Transform>(true))
            {
                if (tf == null) continue;
                if (tf.name == "StarRepairStatusPill" || (tf.name == "RestoreStarButton" && tf.parent != shopContainer))
                {
                    Object.DestroyImmediate(tf.gameObject);
                }
            }

            // Prefer the styled StarRepairBar if present; never spawn a second duplicate pill over it
            Transform starRepairBar = shopContainer.Find("StarRepairBar");
            if (starRepairBar != null)
            {
                var barBtn = starRepairBar.Find("StarRepairButton")?.GetComponent<Button>();
                var barPrice = barBtn != null ? barBtn.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                var barStatus = starRepairBar.Find("StarRepairStatus")?.GetComponent<TextMeshProUGUI>();
                if (barBtn != null && barStatus != null)
                {
                    shopUi.ConfigureStarRepair(barBtn, barPrice, barStatus);
                    EditorUtility.SetDirty(shopUi);
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    return;
                }
            }

            Transform nextTf = shopContainer.Find("NextShiftButton");
            if (nextTf != null)
            {
                var nextRt = nextTf.GetComponent<RectTransform>();
                nextRt.anchoredPosition = new Vector2(245f, -310f);
                nextRt.sizeDelta = new Vector2(430f, 84f);
                var nextLabel = nextTf.GetComponentInChildren<TextMeshProUGUI>(true);
                if (nextLabel != null) nextLabel.text = "WAVE BERIKUTNYA";
            }

            Transform existingRepairTf = shopContainer.Find("RestoreStarButton");
            Button repairBtn;
            TextMeshProUGUI repairPriceTxt;
            TextMeshProUGUI repairStatusTxt;

            var starActive = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/UI/Icons/UI_Icon_Star_Active.png");

            if (existingRepairTf == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                var btnEmerald = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/UI/Frames/UI_Button_Emerald.png");
                var pillBadge = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/2D/UI/Frames/UI_Pill_Badge.png");

                // Status pill above or beside button
                var statusGo = new GameObject("StarRepairStatusPill", typeof(RectTransform), typeof(Image));
                statusGo.transform.SetParent(shopContainer, false);
                var statusRt = statusGo.GetComponent<RectTransform>();
                statusRt.anchoredPosition = new Vector2(-245f, -238f);
                statusRt.sizeDelta = new Vector2(300f, 44f);
                var statusImg = statusGo.GetComponent<Image>();
                statusImg.sprite = pillBadge;
                statusImg.type = Image.Type.Sliced;
                statusImg.color = new Color(0.14f, 0.19f, 0.27f, 1f);
                statusImg.raycastTarget = false;

                var starIconGo = new GameObject("StarIcon", typeof(RectTransform), typeof(Image));
                starIconGo.transform.SetParent(statusGo.transform, false);
                var starIconRt = starIconGo.GetComponent<RectTransform>();
                starIconRt.anchoredPosition = new Vector2(-102f, 0f);
                starIconRt.sizeDelta = new Vector2(28f, 28f);
                var starIconImg = starIconGo.GetComponent<Image>();
                starIconImg.sprite = starActive;
                starIconImg.raycastTarget = false;

                var statusTxtGo = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
                statusTxtGo.transform.SetParent(statusGo.transform, false);
                var statusTxtRt = statusTxtGo.GetComponent<RectTransform>();
                statusTxtRt.anchoredPosition = new Vector2(18f, 0f);
                statusTxtRt.sizeDelta = new Vector2(210f, 36f);
                repairStatusTxt = statusTxtGo.GetComponent<TextMeshProUGUI>();
                if (font != null) repairStatusTxt.font = font;
                repairStatusTxt.fontSize = 22f;
                repairStatusTxt.color = new Color(0.97f, 0.84f, 0.45f, 1f);
                repairStatusTxt.alignment = TextAlignmentOptions.Center;
                repairStatusTxt.text = "Bintang: 5/5";

                // RestoreStarButton
                var btnGo = new GameObject("RestoreStarButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIInteractiveButton));
                btnGo.transform.SetParent(shopContainer, false);
                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchoredPosition = new Vector2(-245f, -310f);
                btnRt.sizeDelta = new Vector2(430f, 84f);

                var btnImg = btnGo.GetComponent<Image>();
                btnImg.sprite = btnEmerald;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;

                repairBtn = btnGo.GetComponent<Button>();
                repairBtn.targetGraphic = btnImg;

                var priceGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                priceGo.transform.SetParent(btnGo.transform, false);
                var priceRt = priceGo.GetComponent<RectTransform>();
                priceRt.anchorMin = Vector2.zero;
                priceRt.anchorMax = Vector2.one;
                priceRt.offsetMin = new Vector2(16f, 8f);
                priceRt.offsetMax = new Vector2(-16f, -8f);
                repairPriceTxt = priceGo.GetComponent<TextMeshProUGUI>();
                if (font != null) repairPriceTxt.font = font;
                repairPriceTxt.fontSize = 26f;
                repairPriceTxt.color = new Color(0.96f, 0.93f, 0.88f, 1f);
                repairPriceTxt.alignment = TextAlignmentOptions.Center;
                repairPriceTxt.text = "+1 Bintang ($12)";
            }
            else
            {
                repairBtn = existingRepairTf.GetComponent<Button>();
                repairPriceTxt = existingRepairTf.GetComponentInChildren<TextMeshProUGUI>(true);
                Transform statusPill = shopContainer.Find("StarRepairStatusPill");
                repairStatusTxt = statusPill != null ? statusPill.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                if (statusPill != null && starActive != null)
                {
                    var starImg = statusPill.Find("StarIcon")?.GetComponent<Image>();
                    if (starImg != null) starImg.sprite = starActive;
                }
            }

            shopUi.ConfigureStarRepair(repairBtn, repairPriceTxt, repairStatusTxt);
            EditorUtility.SetDirty(shopUi);

            // 3. Ensure StartButton label reads MULAI WAVE
            var pauseUi = Object.FindFirstObjectByType<PauseAndOutcomeUI>(FindObjectsInactive.Include);
            if (pauseUi != null)
            {
                Transform startBtnTf = pauseUi.transform.Find("MainMenuPanel/MainMenuModal/StartButton")
                                       ?? pauseUi.transform.Find("MainMenuPanel/MainMenuCard/StartButton");
                if (startBtnTf != null)
                {
                    var label = startBtnTf.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null && label.text.Contains("SHIFT"))
                    {
                        label.text = "MULAI WAVE";
                        EditorUtility.SetDirty(label);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureFiveCardPips(UpgradeCardUI card, Sprite trackSprite, Sprite fillSprite)
        {
            if (card == null) return;
            var so = new SerializedObject(card);
            var pipsProp = so.FindProperty("levelPips");
            if (pipsProp == null) return;

            // Remove old PipTrack_* children and rebuild 5 evenly spaced pips
            Transform cardTf = card.transform;
            for (int i = cardTf.childCount - 1; i >= 0; i--)
            {
                var child = cardTf.GetChild(i);
                if (child.name.StartsWith("PipTrack_"))
                    Object.DestroyImmediate(child.gameObject);
            }

            pipsProp.arraySize = 5;
            for (int p = 0; p < 5; p++)
            {
                var trackGo = new GameObject($"PipTrack_{p}", typeof(RectTransform), typeof(Image));
                trackGo.transform.SetParent(cardTf, false);
                var trackRt = trackGo.GetComponent<RectTransform>();
                trackRt.anchoredPosition = new Vector2(-124f + p * 62f, -86f);
                trackRt.sizeDelta = new Vector2(58f, 34f);
                var trackImg = trackGo.GetComponent<Image>();
                trackImg.sprite = trackSprite;
                trackImg.type = Image.Type.Sliced;
                trackImg.raycastTarget = false;

                var fillGo = new GameObject("PipFill", typeof(RectTransform), typeof(Image));
                fillGo.transform.SetParent(trackGo.transform, false);
                var fillRt = fillGo.GetComponent<RectTransform>();
                fillRt.anchoredPosition = Vector2.zero;
                fillRt.sizeDelta = new Vector2(50f, 28f);
                var fillImg = fillGo.GetComponent<Image>();
                fillImg.sprite = fillSprite;
                fillImg.type = Image.Type.Sliced;
                fillImg.color = new Color(0.90f, 0.72f, 0.29f, 1f);
                fillImg.raycastTarget = false;

                pipsProp.GetArrayElementAtIndex(p).objectReferenceValue = fillImg;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
        }
    }
}
