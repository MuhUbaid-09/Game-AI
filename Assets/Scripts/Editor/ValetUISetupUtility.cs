using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.UI;

namespace ValetNgebut.Editor
{
    public static class ValetUISetupUtility
    {
        private const string MainScenePath = "Assets/Scenes/MainGame.unity";
        private const string GuestPrefabPath = "Assets/Prefabs/Guest.prefab";
        private const string FloatingTextPrefabPath = "Assets/Prefabs/FloatingText.prefab";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string LimelightTtfPath = "Assets/UI/Fonts/Limelight/Limelight-Regular.ttf";
        private const string PlusJakartaTtfPath = "Assets/UI/Fonts/Plus_Jakarta_Sans/static/PlusJakartaSans-Bold.ttf";
        private const string SpaceGroteskTtfPath = "Assets/UI/Fonts/Space_Grotesk/static/SpaceGrotesk-Bold.ttf";

        private const string LimelightSdfPath = "Assets/UI/Fonts/Limelight-Regular SDF.asset";
        private const string PlusJakartaSdfPath = "Assets/UI/Fonts/PlusJakartaSans-Bold SDF.asset";
        private const string SpaceGroteskSdfPath = "Assets/UI/Fonts/SpaceGrotesk-Bold SDF.asset";

        private static readonly Color GoldHighlight = new Color(0.97f, 0.84f, 0.45f, 1f);
        private static readonly Color GoldTrim = new Color(0.90f, 0.72f, 0.29f, 1f);
        private static readonly Color CreamInk = new Color(0.96f, 0.93f, 0.88f, 1f);
        private static readonly Color DarkInk = new Color(0.12f, 0.14f, 0.17f, 1f);
        private static readonly Color EmeraldText = new Color(0.35f, 0.92f, 0.52f, 1f);
        private static readonly Color SkyMuted = new Color(0.75f, 0.86f, 0.97f, 1f);

        private static readonly Dictionary<string, Vector4> FrameBorders = new Dictionary<string, Vector4>
        {
            { "Assets/2D/UI/Frames/UI_Panel_NavyBrass.png", new Vector4(136f, 136f, 136f, 136f) },
            { "Assets/2D/UI/Frames/UI_Panel_CreamReceipt.png", new Vector4(84f, 84f, 84f, 84f) },
            { "Assets/2D/UI/Frames/UI_Card_SlateBrass.png", new Vector4(64f, 64f, 64f, 112f) },
            { "Assets/2D/UI/Frames/UI_Box_CompactSlate.png", new Vector4(28f, 28f, 28f, 28f) },
            { "Assets/2D/UI/Frames/UI_Bar_TopHUD.png", new Vector4(48f, 28f, 48f, 28f) },
            { "Assets/2D/UI/Frames/UI_Button_Emerald.png", new Vector4(36f, 28f, 36f, 28f) },
            { "Assets/2D/UI/Frames/UI_Button_Gold.png", new Vector4(36f, 28f, 36f, 28f) },
            { "Assets/2D/UI/Frames/UI_Button_Crimson.png", new Vector4(36f, 28f, 36f, 28f) },
            { "Assets/2D/UI/Frames/UI_Button_Slate.png", new Vector4(36f, 28f, 36f, 28f) },
            { "Assets/2D/UI/Frames/UI_Pill_Badge.png", new Vector4(24f, 22f, 24f, 22f) },
            { "Assets/2D/UI/Frames/UI_Tag_Small.png", new Vector4(14f, 12f, 14f, 12f) },
            { "Assets/2D/UI/Frames/UI_Progress_Track.png", new Vector4(28f, 16f, 28f, 16f) },
            { "Assets/2D/UI/Frames/UI_Progress_Fill.png", new Vector4(24f, 14f, 24f, 14f) },
            { "Assets/2D/UI/Frames/UI_Keycap_Plate.png", new Vector4(16f, 20f, 16f, 14f) },
        };

        [MenuItem("ValetNgebut/Apply Grand Hotel UI Overhaul")]
        public static void ApplyAll()
        {
            ConfigureAllUISprites();
            GenerateOrUpdateTMPFonts();
            AssignUpgradeIcons();
            UpgradeWorldSpacePrefabs();
            UpgradeCarImmunityPrefabs();
            RebuildMainCanvasUI();
            AssetDatabase.SaveAssets();
            Debug.Log("[ValetUISetupUtility] Grand Hotel UI Overhaul applied successfully.");
        }

        public static void UpgradeCarImmunityPrefabs()
        {
            string[] carPrefabs =
            {
                "Assets/Prefabs/CityCar.prefab",
                "Assets/Prefabs/SportCar.prefab",
                "Assets/Prefabs/SUVCar.prefab"
            };
            foreach (string path in carPrefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                var dmg = root.GetComponent<ValetNgebut.Entities.CarDamageHandler>();
                if (dmg != null)
                {
                    var so = new SerializedObject(dmg);
                    var prop = so.FindProperty("hitCooldownSeconds");
                    if (prop != null && prop.floatValue < 2.5f)
                    {
                        prop.floatValue = 2.5f;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(dmg);
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void GenerateOrUpdateTMPFonts()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            CreateStaticTmpFont(LimelightTtfPath, LimelightSdfPath, fallback);
            CreateStaticTmpFont(PlusJakartaTtfPath, PlusJakartaSdfPath, fallback);
            CreateStaticTmpFont(SpaceGroteskTtfPath, SpaceGroteskSdfPath, fallback);
        }

        private static TMP_FontAsset CreateStaticTmpFont(string ttfPath, string outAssetPath, TMP_FontAsset fallback)
        {
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (sourceFont == null)
            {
                Debug.LogWarning($"[ValetUISetupUtility] Missing font file: {ttfPath}");
                return null;
            }

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outAssetPath) != null)
                AssetDatabase.DeleteAsset(outAssetPath);

            // Latin sampling 80pt with 8px padding (10% ratio), 1024x1024 SDFAA atlas
            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                80,
                8,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                false);

            if (fontAsset == null)
            {
                Debug.LogError($"[ValetUISetupUtility] Failed to create TMP_FontAsset from {ttfPath}");
                return null;
            }

            fontAsset.name = System.IO.Path.GetFileNameWithoutExtension(outAssetPath);
            var face = fontAsset.faceInfo;
            face.scale = 1f;
            fontAsset.faceInfo = face;

            var sb = new StringBuilder();
            for (int c = 32; c <= 126; c++) sb.Append((char)c);
            sb.Append('\u2014'); // —
            sb.Append('\u2013'); // –
            sb.Append('\u2019'); // ’
            sb.Append('\u201C'); // “
            sb.Append('\u201D'); // ”
            sb.Append('\u2022'); // •
            fontAsset.TryAddCharacters(sb.ToString(), out _);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                        fontAsset.atlasTextures[i].name = $"{fontAsset.name} Atlas";
                }
            }
            if (fontAsset.material != null)
                fontAsset.material.name = $"{fontAsset.name} Material";

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            if (fallback != null)
            {
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            }

            AssetDatabase.CreateAsset(fontAsset, outAssetPath);
            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            if (fontAsset.material != null)
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            fontAsset.ReadFontAssetDefinition();
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        public static void ConfigureAllUISprites()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/2D/UI" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool isTiled = path.Contains("/Tiled/");
                bool isFrame = FrameBorders.TryGetValue(path, out Vector4 border);

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = isTiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 100f;
                importer.spriteBorder = isFrame ? border : Vector4.zero;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spriteBorder = isFrame ? border : Vector4.zero;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }
        }

        public static void AssignUpgradeIcons()
        {
            AssignIcon("Assets/Data/Upgrade_Speed.asset", "Assets/2D/UI/Icons/UI_Upgrade_Speed.png");
            AssignIcon("Assets/Data/Upgrade_Handling.asset", "Assets/2D/UI/Icons/UI_Upgrade_Handling.png");
            AssignIcon("Assets/Data/Upgrade_Mood.asset", "Assets/2D/UI/Icons/UI_Upgrade_Mood.png");
            AssignIcon("Assets/Data/Upgrade_Tip.asset", "Assets/2D/UI/Icons/UI_Upgrade_Tip.png");
        }

        private static void AssignIcon(string upgradeAssetPath, string spritePath)
        {
            var data = AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(upgradeAssetPath);
            var sprite = LoadSprite(spritePath);
            if (data == null || sprite == null) return;
            data.icon = sprite;
            EditorUtility.SetDirty(data);
        }

        public static void UpgradeWorldSpacePrefabs()
        {
            var guestRoot = PrefabUtility.LoadPrefabContents(GuestPrefabPath);
            if (guestRoot != null)
            {
                var bubbleCtrl = guestRoot.GetComponentInChildren<WorldSpaceBubbleUI>(true);
                var bubbleRootTf = guestRoot.transform.Find("BubbleCanvas/BubbleRoot");
                if (bubbleCtrl != null && bubbleRootTf != null)
                {
                    var iconBgImg = bubbleRootTf.Find("IconBg")?.GetComponent<UnityEngine.UI.Image>();
                    var timerRingImg = bubbleRootTf.Find("TimerRing")?.GetComponent<UnityEngine.UI.Image>();
                    var vipImg = bubbleRootTf.Find("VipBadge")?.GetComponent<UnityEngine.UI.Image>();
                    var overflowImg = bubbleRootTf.Find("OverflowBadge")?.GetComponent<UnityEngine.UI.Image>();
                    var modeLabel = bubbleRootTf.Find("ModeLabel")?.GetComponent<TextMeshProUGUI>();

                    Transform frameTf = bubbleRootTf.Find("BubbleFrame");
                    if (frameTf == null)
                    {
                        var frameImg = CreateImage("BubbleFrame", bubbleRootTf, LoadSprite("Assets/2D/UI/WorldSpace/UI_Bubble_Frame.png"), new Vector2(76f, 76f), Color.white, false);
                        frameImg.rectTransform.anchoredPosition = new Vector2(0f, -4f);
                        frameImg.transform.SetAsFirstSibling();
                    }
                    else
                    {
                        var frameImg = frameTf.GetComponent<UnityEngine.UI.Image>();
                        if (frameImg != null)
                        {
                            frameImg.sprite = LoadSprite("Assets/2D/UI/WorldSpace/UI_Bubble_Frame.png");
                            frameImg.color = Color.white;
                            frameImg.raycastTarget = false;
                        }
                    }

                    if (iconBgImg != null)
                    {
                        var circle = LoadSprite("Assets/2D/CircleSprite.png");
                        if (circle != null) iconBgImg.sprite = circle;
                        iconBgImg.rectTransform.sizeDelta = new Vector2(52f, 52f);
                    }

                    if (timerRingImg != null)
                    {
                        timerRingImg.sprite = LoadSprite("Assets/2D/UI/WorldSpace/UI_Bubble_Ring.png");
                        timerRingImg.type = UnityEngine.UI.Image.Type.Filled;
                        timerRingImg.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
                        timerRingImg.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
                        timerRingImg.rectTransform.sizeDelta = new Vector2(68f, 68f);
                    }

                    Transform modeIconTf = bubbleRootTf.Find("ModeIcon");
                    UnityEngine.UI.Image modeIconImg = modeIconTf == null
                        ? CreateImage("ModeIcon", bubbleRootTf, LoadSprite("Assets/2D/UI/WorldSpace/UI_Icon_KeyGold.png"), new Vector2(36f, 36f), Color.white, false)
                        : modeIconTf.GetComponent<UnityEngine.UI.Image>();

                    if (iconBgImg != null && modeIconImg != null)
                        modeIconImg.transform.SetSiblingIndex(iconBgImg.transform.GetSiblingIndex() + 1);

                    if (vipImg != null)
                    {
                        vipImg.sprite = LoadSprite("Assets/2D/UI/WorldSpace/UI_Icon_CrownVIP.png");
                        vipImg.color = Color.white;
                        vipImg.rectTransform.sizeDelta = new Vector2(34f, 28f);
                        vipImg.rectTransform.anchoredPosition = new Vector2(0f, 38f);
                    }

                    if (overflowImg != null)
                    {
                        overflowImg.sprite = LoadSprite("Assets/2D/UI/WorldSpace/UI_Icon_AlertBang.png");
                        overflowImg.color = Color.white;
                        overflowImg.rectTransform.sizeDelta = new Vector2(26f, 26f);
                        overflowImg.rectTransform.anchoredPosition = new Vector2(30f, 26f);
                    }

                    if (modeLabel != null)
                    {
                        var numFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SpaceGroteskSdfPath);
                        if (numFont != null) modeLabel.font = numFont;
                        modeLabel.fontStyle = FontStyles.Bold;
                        StyleTextOutline(modeLabel, 0.24f);
                    }

                    bubbleCtrl.ConfigureIcons(
                        modeIconImg,
                        LoadSprite("Assets/2D/UI/WorldSpace/UI_Icon_KeyGold.png"),
                        LoadSprite("Assets/2D/UI/WorldSpace/UI_Icon_CarSilhouette.png"));
                }
                PrefabUtility.SaveAsPrefabAsset(guestRoot, GuestPrefabPath);
                PrefabUtility.UnloadPrefabContents(guestRoot);
            }

            var ftRoot = PrefabUtility.LoadPrefabContents(FloatingTextPrefabPath);
            if (ftRoot != null)
            {
                var tmp = ftRoot.GetComponentInChildren<TextMeshProUGUI>(true);
                if (tmp != null)
                {
                    var numFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SpaceGroteskSdfPath);
                    if (numFont != null) tmp.font = numFont;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.fontSize = 32f;
                    StyleTextOutline(tmp, 0.26f);
                }
                PrefabUtility.SaveAsPrefabAsset(ftRoot, FloatingTextPrefabPath);
                PrefabUtility.UnloadPrefabContents(ftRoot);
            }
        }

        public static void RebuildMainCanvasUI()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != MainScenePath)
                scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            var fallbackFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LimelightSdfPath) ?? fallbackFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PlusJakartaSdfPath) ?? fallbackFont;
            var numFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SpaceGroteskSdfPath) ?? bodyFont;
            var gm = Object.FindFirstObjectByType<GameManager>();
            var eco = Object.FindFirstObjectByType<EconomyManager>();
            var rainCtrl = Object.FindFirstObjectByType<RainOverlayController>();
            var cam = Camera.main;

            EnsureSingleEventSystem();

            GameObject canvasGo = GameObject.Find("MainCanvas");
            if (canvasGo == null)
            {
                canvasGo = new GameObject("MainCanvas");
                var canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }
            else
            {
                var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.matchWidthOrHeight = 0.5f;
                }
            }

            for (int i = canvasGo.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(canvasGo.transform.GetChild(i).gameObject);

            DestroyExistingComponents<HUDController>(canvasGo);
            DestroyExistingComponents<PauseAndOutcomeUI>(canvasGo);
            DestroyExistingComponents<ShiftSummaryUI>(canvasGo);
            DestroyExistingComponents<UpgradeShopUI>(canvasGo);
            DestroyExistingComponents<OffscreenIndicatorUI>(canvasGo);
            DestroyExistingComponents<ActiveCarHUD>(canvasGo);

            // Load Sprites
            Sprite tileCarpet = LoadSprite("Assets/2D/UI/Tiled/UI_Tile_CarpetPattern.png");
            Sprite tileNavy = LoadSprite("Assets/2D/UI/Tiled/UI_Tile_NavyPinstripe.png");
            Sprite tileCream = LoadSprite("Assets/2D/UI/Tiled/UI_Tile_CreamLinen.png");

            Sprite panelNavyBrass = LoadSprite("Assets/2D/UI/Frames/UI_Panel_NavyBrass.png");
            Sprite panelCream = LoadSprite("Assets/2D/UI/Frames/UI_Panel_CreamReceipt.png");
            Sprite cardSlate = LoadSprite("Assets/2D/UI/Frames/UI_Card_SlateBrass.png");
            Sprite boxCompact = LoadSprite("Assets/2D/UI/Frames/UI_Box_CompactSlate.png");
            Sprite barTopHud = LoadSprite("Assets/2D/UI/Frames/UI_Bar_TopHUD.png");
            Sprite btnEmerald = LoadSprite("Assets/2D/UI/Frames/UI_Button_Emerald.png");
            Sprite btnGold = LoadSprite("Assets/2D/UI/Frames/UI_Button_Gold.png");
            Sprite btnCrimson = LoadSprite("Assets/2D/UI/Frames/UI_Button_Crimson.png");
            Sprite btnSlate = LoadSprite("Assets/2D/UI/Frames/UI_Button_Slate.png");
            Sprite pillBadge = LoadSprite("Assets/2D/UI/Frames/UI_Pill_Badge.png");
            Sprite tagSmall = LoadSprite("Assets/2D/UI/Frames/UI_Tag_Small.png");
            Sprite progTrack = LoadSprite("Assets/2D/UI/Frames/UI_Progress_Track.png");
            Sprite progFill = LoadSprite("Assets/2D/UI/Frames/UI_Progress_Fill.png");
            Sprite keycapPlate = LoadSprite("Assets/2D/UI/Frames/UI_Keycap_Plate.png");

            Sprite starActive = LoadSprite("Assets/2D/UI/Icons/UI_Icon_Star_Active.png");
            Sprite starEmpty = LoadSprite("Assets/2D/UI/Icons/UI_Icon_Star_Empty.png");
            Sprite iconCash = LoadSprite("Assets/2D/UI/Icons/UI_Icon_Cash.png");
            Sprite iconGuestWave = LoadSprite("Assets/2D/UI/Icons/UI_Icon_GuestWave.png");
            Sprite iconPause = LoadSprite("Assets/2D/UI/Icons/UI_Icon_PauseGear.png");
            Sprite iconSun = LoadSprite("Assets/2D/UI/Icons/UI_Icon_Sun.png");
            Sprite iconRain = LoadSprite("Assets/2D/UI/Icons/UI_Icon_RainCloud.png");
            Sprite iconCarHp = LoadSprite("Assets/2D/UI/Icons/UI_Icon_CarHP.png");
            Sprite iconUpgradable = LoadSprite("Assets/2D/UI/Icons/UI_Icon_Upgradable.png");
            Sprite emblemTitle = LoadSprite("Assets/2D/UI/Icons/UI_Emblem_ValetTitle.png");
            Sprite badgeFired = LoadSprite("Assets/2D/UI/Icons/UI_Badge_FiredStamp.png");
            Sprite badgeVictory = LoadSprite("Assets/2D/UI/Icons/UI_Badge_VictoryTrophy.png");

            Sprite offscreenPin = LoadSprite("Assets/2D/UI/WorldSpace/UI_Offscreen_Pin.png");
            Sprite rainVignette = LoadSprite("Assets/2D/UI/WorldSpace/UI_Rain_Vignette.png");

            // 1. Rain Tint Overlay
            var rainOverlay = CreateFullStretchPanel("RainTintOverlay", canvasGo.transform, rainVignette, new Color(0.65f, 0.80f, 1f, 0.72f), false);
            rainOverlay.SetActive(false);
            if (rainCtrl != null)
            {
                var so = new SerializedObject(rainCtrl);
                so.FindProperty("rainTintOverlay").objectReferenceValue = rainOverlay;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rainCtrl);
            }

            // 2. Offscreen Indicators
            var offContainer = CreateFullStretchEmpty("OffscreenIndicators", canvasGo.transform);
            var offMarkerPrefab = CreateImage("OffscreenMarkerPrefab", offContainer.transform, offscreenPin, new Vector2(44f, 44f), GoldHighlight, false);
            offMarkerPrefab.gameObject.SetActive(false);
            var offUi = canvasGo.AddComponent<OffscreenIndicatorUI>();
            offUi.Configure(cam, offContainer.GetComponent<RectTransform>(), offMarkerPrefab);

            // 3. HUD Panel
            var hudRoot = CreateFullStretchEmpty("HUDPanel", canvasGo.transform);

            var topBar = CreateSlicedImage("TopBar", hudRoot.transform, barTopHud, new Vector2(1860f, 96f), Color.white, false);
            SetAnchorPivotPos(topBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f));

            // 5 Star Icons (Left: -855 .. -647)
            var stars = new UnityEngine.UI.Image[5];
            for (int i = 0; i < 5; i++)
            {
                stars[i] = CreateImage($"Star_{i}", topBar.transform, starActive, new Vector2(44f, 44f), Color.white, false);
                stars[i].rectTransform.anchoredPosition = new Vector2(-855f + i * 50f, 2f);
            }

            // Money Cluster (Left-Mid: -460)
            var moneyGroup = CreateEmptyRect("MoneyGroup", topBar.transform, new Vector2(250f, 64f));
            moneyGroup.anchoredPosition = new Vector2(-465f, 2f);
            var cashImg = CreateImage("CashIcon", moneyGroup, iconCash, new Vector2(44f, 44f), Color.white, false);
            cashImg.rectTransform.anchoredPosition = new Vector2(-82f, 0f);
            var moneyText = CreateText("MoneyText", moneyGroup, numFont, "$0", 34f, EmeraldText, TextAlignmentOptions.MidlineLeft);
            moneyText.textWrappingMode = TextWrappingModes.NoWrap;
            moneyText.overflowMode = TextOverflowModes.Ellipsis;
            moneyText.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            moneyText.rectTransform.sizeDelta = new Vector2(168f, 52f);

            // Wave Name + Weather (Center: 0)
            var shiftGroup = CreateEmptyRect("ShiftGroup", topBar.transform, new Vector2(560f, 64f));
            shiftGroup.anchoredPosition = new Vector2(-10f, 2f);
            var weatherImg = CreateImage("WeatherIcon", shiftGroup, iconSun, new Vector2(40f, 40f), Color.white, false);
            weatherImg.rectTransform.anchoredPosition = new Vector2(-236f, 0f);
            var shiftText = CreateText("ShiftNameText", shiftGroup, bodyFont, "Wave 1: Shift Pagi Cerah", 27f, CreamInk, TextAlignmentOptions.MidlineLeft);
            shiftText.textWrappingMode = TextWrappingModes.NoWrap;
            shiftText.overflowMode = TextOverflowModes.Ellipsis;
            shiftText.enableAutoSizing = true;
            shiftText.fontSizeMin = 20f;
            shiftText.fontSizeMax = 27f;
            shiftText.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            shiftText.rectTransform.sizeDelta = new Vector2(465f, 52f);

            // Wave Guest Progress ("Tamu: 0/5") + Icon (Right-Mid: 615) — single line guaranteed!
            var waveGuestImg = CreateImage("WaveGuestIcon", topBar.transform, iconGuestWave, new Vector2(42f, 42f), Color.white, false);
            waveGuestImg.rectTransform.anchoredPosition = new Vector2(495f, 2f);
            var timerText = CreateText("TimerText", topBar.transform, numFont, "Tamu: 0/5", 30f, CreamInk, TextAlignmentOptions.MidlineLeft);
            timerText.textWrappingMode = TextWrappingModes.NoWrap;
            timerText.overflowMode = TextOverflowModes.Ellipsis;
            timerText.rectTransform.anchoredPosition = new Vector2(632f, 2f);
            timerText.rectTransform.sizeDelta = new Vector2(215f, 52f);

            // Pause Button (Far Right: 855)
            var pauseBtnImg = CreateImage("HudPauseButton", topBar.transform, iconPause, new Vector2(54f, 54f), Color.white, true);
            pauseBtnImg.rectTransform.anchoredPosition = new Vector2(855f, 2f);
            var pauseBtn = pauseBtnImg.gameObject.AddComponent<UnityEngine.UI.Button>();
            pauseBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            pauseBtnImg.gameObject.AddComponent<UIInteractiveButton>();

            // Rush Hour Badge (Top-Center below TopBar, safe 9-slice pill 400x54)
            var rushBadge = CreateSlicedImage("RushHourBadge", hudRoot.transform, pillBadge, new Vector2(400f, 54f), new Color(0.88f, 0.24f, 0.20f, 0.96f), false);
            SetAnchorPivotPos(rushBadge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f));
            var rushTxt = CreateText("RushText", rushBadge.transform, bodyFont, "RUSH HOUR! TAMU RAMAI!", 20f, CreamInk, TextAlignmentOptions.Center);
            rushTxt.textWrappingMode = TextWrappingModes.NoWrap;
            rushTxt.enableAutoSizing = true;
            rushTxt.fontSizeMin = 15f;
            rushTxt.fontSizeMax = 20f;
            rushTxt.rectTransform.sizeDelta = new Vector2(344f, 40f);
            rushBadge.gameObject.AddComponent<UIPanelAnimator>().Configure(UIPanelAnimator.AnimationMode.ContinuousPulse);
            rushBadge.gameObject.SetActive(false);

            // Lobby Overflow Badge (Top-Left below TopBar, safe 9-slice pill 420x54)
            var overflowBadge = CreateSlicedImage("LobbyOverflowBadge", hudRoot.transform, pillBadge, new Vector2(420f, 54f), new Color(0.92f, 0.55f, 0.14f, 0.96f), false);
            SetAnchorPivotPos(overflowBadge.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-470f, -124f));
            var overflowTxt = CreateText("OverflowText", overflowBadge.transform, bodyFont, "LOBI PENUH! (1.5x SABAR)", 19f, CreamInk, TextAlignmentOptions.Center);
            overflowTxt.textWrappingMode = TextWrappingModes.NoWrap;
            overflowTxt.enableAutoSizing = true;
            overflowTxt.fontSizeMin = 14f;
            overflowTxt.fontSizeMax = 19f;
            overflowTxt.rectTransform.sizeDelta = new Vector2(364f, 40f);
            overflowBadge.gameObject.AddComponent<UIPanelAnimator>().Configure(UIPanelAnimator.AnimationMode.ContinuousPulse);
            overflowBadge.gameObject.SetActive(false);

            // Interact Prompt (Bottom Center: larger keycap 52x52 + action text without duplicate "[E] ")
            var promptRoot = CreateSlicedImage("InteractPrompt", hudRoot.transform, pillBadge, new Vector2(410f, 70f), new Color(0.14f, 0.18f, 0.25f, 0.96f), false);
            SetAnchorPivotPos(promptRoot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f));
            var keycapImg = CreateSlicedImage("KeycapPlate", promptRoot.transform, keycapPlate, new Vector2(52f, 52f), Color.white, false);
            keycapImg.rectTransform.anchoredPosition = new Vector2(-148f, 0f);
            var keycapTxt = CreateText("KeycapLetter", keycapImg.transform, numFont, "E", 22f, DarkInk, TextAlignmentOptions.Center);
            keycapTxt.outlineWidth = 0f;
            keycapTxt.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            var promptText = CreateText("PromptText", promptRoot.transform, bodyFont, "Ambil Kunci", 24f, GoldHighlight, TextAlignmentOptions.MidlineLeft);
            promptText.textWrappingMode = TextWrappingModes.NoWrap;
            promptText.enableAutoSizing = true;
            promptText.fontSizeMin = 17f;
            promptText.fontSizeMax = 24f;
            promptText.rectTransform.anchoredPosition = new Vector2(30f, 0f);
            promptText.rectTransform.sizeDelta = new Vector2(276f, 48f);
            promptRoot.gameObject.AddComponent<UIPanelAnimator>().Configure(UIPanelAnimator.AnimationMode.ContinuousPulse);
            promptRoot.gameObject.SetActive(false);

            // Active Car Status Widget (Bottom Right)
            var carWidget = CreateSlicedImage("ActiveCarWidget", hudRoot.transform, boxCompact, new Vector2(380f, 144f), Color.white, false);
            SetAnchorPivotPos(carWidget.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f));
            var carHpIcon = CreateImage("CarHpIcon", carWidget.transform, iconCarHp, new Vector2(42f, 42f), Color.white, false);
            carHpIcon.rectTransform.anchoredPosition = new Vector2(-142f, 34f);
            var carTypeTxt = CreateText("CarTypeText", carWidget.transform, bodyFont, "City Car", 23f, GoldHighlight, TextAlignmentOptions.MidlineLeft);
            carTypeTxt.textWrappingMode = TextWrappingModes.NoWrap;
            carTypeTxt.rectTransform.anchoredPosition = new Vector2(-12f, 36f);
            carTypeTxt.rectTransform.sizeDelta = new Vector2(190f, 34f);

            var carVipBadge = CreateSlicedImage("CarVipTag", carWidget.transform, tagSmall, new Vector2(82f, 32f), new Color(0.86f, 0.18f, 0.22f, 1f), false);
            carVipBadge.rectTransform.anchoredPosition = new Vector2(130f, 36f);
            var carVipTxt = CreateText("VipText", carVipBadge.transform, numFont, "VIP", 16f, GoldHighlight, TextAlignmentOptions.Center);
            carVipTxt.rectTransform.sizeDelta = new Vector2(68f, 26f);

            var carMissionTxt = CreateText("CarMissionText", carWidget.transform, bodyFont, "Misi: Parkir di Slot Kosong", 18f, CreamInk, TextAlignmentOptions.MidlineLeft);
            carMissionTxt.textWrappingMode = TextWrappingModes.NoWrap;
            carMissionTxt.enableAutoSizing = true;
            carMissionTxt.fontSizeMin = 14f;
            carMissionTxt.fontSizeMax = 18f;
            carMissionTxt.rectTransform.anchoredPosition = new Vector2(12f, 2f);
            carMissionTxt.rectTransform.sizeDelta = new Vector2(320f, 28f);

            var hpTrack = CreateSlicedImage("HpTrack", carWidget.transform, progTrack, new Vector2(256f, 32f), Color.white, false);
            hpTrack.rectTransform.anchoredPosition = new Vector2(-34f, -36f);
            var hpFill = CreateImage("HpFill", hpTrack.transform, progFill, new Vector2(244f, 20f), EmeraldText, false);
            hpFill.type = UnityEngine.UI.Image.Type.Filled;
            hpFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            hpFill.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            var hpValueTxt = CreateText("HpValueText", carWidget.transform, numFont, "100%", 20f, CreamInk, TextAlignmentOptions.MidlineRight);
            hpValueTxt.textWrappingMode = TextWrappingModes.NoWrap;
            hpValueTxt.rectTransform.anchoredPosition = new Vector2(132f, -36f);
            hpValueTxt.rectTransform.sizeDelta = new Vector2(72f, 30f);

            carWidget.gameObject.SetActive(false);
            var activeCarHud = canvasGo.AddComponent<ActiveCarHUD>();
            activeCarHud.Configure(carWidget.gameObject, carTypeTxt, carMissionTxt, carVipBadge.gameObject, hpFill, hpValueTxt);

            var hudCtrl = canvasGo.AddComponent<HUDController>();
            hudCtrl.Configure(hudRoot, stars, moneyText, timerText, shiftText, rushBadge.gameObject, overflowBadge.gameObject, promptRoot.gameObject, promptText);
            hudCtrl.ConfigureExtras(pauseBtn, weatherImg, iconSun, iconRain, starActive, starEmpty, moneyGroup);
            hudRoot.SetActive(false);

            // 4. MainMenu Panel
            var mainMenu = CreateTiledFullPanel("MainMenuPanel", canvasGo.transform, tileCarpet, new Color(0.86f, 0.86f, 0.88f, 1f), 1.4f);
            var mmCard = CreateAnimatedModal("MainMenuModal", mainMenu.transform, panelNavyBrass, new Vector2(920f, 690f));

            var mmEmblem = CreateImage("TitleEmblem", mmCard.transform, emblemTitle, new Vector2(480f, 240f), Color.white, false);
            mmEmblem.rectTransform.anchoredPosition = new Vector2(0f, 192f);
            var ribbonLabel = CreateText("HotelRibbonText", mmEmblem.transform, bodyFont, "GRAND MEGAH HOTEL", 19f, GoldHighlight, TextAlignmentOptions.Center);
            ribbonLabel.textWrappingMode = TextWrappingModes.NoWrap;
            ribbonLabel.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            ribbonLabel.rectTransform.sizeDelta = new Vector2(280f, 34f);

            var mmTitle = CreateText("Title", mmCard.transform, displayFont, "VALET NGEBUT", 58f, GoldHighlight, TextAlignmentOptions.Center);
            mmTitle.outlineWidth = 0.10f;
            mmTitle.rectTransform.anchoredPosition = new Vector2(0f, 38f);
            mmTitle.rectTransform.sizeDelta = new Vector2(780f, 76f);

            var mmSub = CreateText("Sub", mmCard.transform, bodyFont, "Parkir Cepat, Cermat & Berkelas", 23f, CreamInk, TextAlignmentOptions.Center);
            mmSub.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            mmSub.rectTransform.sizeDelta = new Vector2(760f, 40f);

            var mmCtrlBox = CreateSlicedImage("ControlsLegend", mmCard.transform, boxCompact, new Vector2(680f, 150f), Color.white, false);
            mmCtrlBox.rectTransform.anchoredPosition = new Vector2(0f, -120f);
            BuildControlsStrip(mmCtrlBox.transform, keycapPlate, numFont, bodyFont, 18f);

            var startBtn = CreateHotelButton("StartButton", mmCard.transform, btnEmerald, bodyFont, "MULAI WAVE", new Vector2(0f, -250f), new Vector2(360f, 84f), CreamInk, 29f);

            // 5. Shift Intro Panel
            var introPanel = CreateTiledFullPanel("ShiftIntroPanel", canvasGo.transform, tileNavy, new Color(1f, 1f, 1f, 0.88f), 1.5f);
            var introCard = CreateAnimatedModal("ShiftIntroBanner", introPanel.transform, panelNavyBrass, new Vector2(820f, 380f));
            var introText = CreateText("IntroText", introCard.transform, displayFont, "WAVE 1\nShift Pagi Cerah\nSIAP KERJA!", 40f, GoldHighlight, TextAlignmentOptions.Center);
            introText.outlineWidth = 0.10f;
            introText.rectTransform.sizeDelta = new Vector2(700f, 270f);
            introPanel.SetActive(false);

            // 6. Pause Panel
            var pausePanel = CreateTiledFullPanel("PausePanel", canvasGo.transform, tileNavy, new Color(1f, 1f, 1f, 0.82f), 1.5f);
            var pauseCard = CreateAnimatedModal("PauseModal", pausePanel.transform, panelNavyBrass, new Vector2(740f, 570f));
            var pauseTitle = CreateText("PauseTitle", pauseCard.transform, displayFont, "WAVE DIJEDA", 44f, GoldHighlight, TextAlignmentOptions.Center);
            pauseTitle.outlineWidth = 0.10f;
            pauseTitle.rectTransform.anchoredPosition = new Vector2(0f, 188f);
            pauseTitle.rectTransform.sizeDelta = new Vector2(560f, 64f);

            var pauseCtrlBox = CreateSlicedImage("PauseControls", pauseCard.transform, boxCompact, new Vector2(640f, 150f), Color.white, false);
            pauseCtrlBox.rectTransform.anchoredPosition = new Vector2(0f, 70f);
            BuildControlsStrip(pauseCtrlBox.transform, keycapPlate, numFont, bodyFont, 18f);

            var resumeBtn = CreateHotelButton("ResumeButton", pauseCard.transform, btnEmerald, bodyFont, "LANJUT", new Vector2(0f, -76f), new Vector2(330f, 76f), CreamInk, 27f);
            var pauseMenuBtn = CreateHotelButton("MenuButton", pauseCard.transform, btnCrimson, bodyFont, "MENU UTAMA", new Vector2(0f, -168f), new Vector2(330f, 76f), CreamInk, 25f);
            pausePanel.SetActive(false);

            // 7. GameOver Panel
            var gameOverPanel = CreateTiledFullPanel("GameOverPanel", canvasGo.transform, tileCarpet, new Color(0.65f, 0.25f, 0.28f, 0.94f), 1.4f);
            var goCard = CreateAnimatedModal("GameOverModal", gameOverPanel.transform, panelNavyBrass, new Vector2(700f, 560f));
            var goBadge = CreateImage("FiredBadge", goCard.transform, badgeFired, new Vector2(150f, 150f), Color.white, false);
            goBadge.rectTransform.anchoredPosition = new Vector2(0f, 155f);
            var goTitle = CreateText("GameOverTitle", goCard.transform, displayFont, "DIPECAT! (0 BINTANG)", 36f, new Color(1f, 0.42f, 0.36f, 1f), TextAlignmentOptions.Center);
            goTitle.outlineWidth = 0.10f;
            goTitle.rectTransform.anchoredPosition = new Vector2(0f, 28f);
            goTitle.rectTransform.sizeDelta = new Vector2(600f, 64f);
            var goSub = CreateText("GameOverSub", goCard.transform, bodyFont, "Reputasi valet hotel habis. Coba lagi dan jaga kesabaran tamu!", 20f, CreamInk, TextAlignmentOptions.Center);
            goSub.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            goSub.rectTransform.sizeDelta = new Vector2(560f, 54f);
            var retryBtn = CreateHotelButton("RetryButton", goCard.transform, btnEmerald, bodyFont, "COBA LAGI", new Vector2(-148f, -155f), new Vector2(250f, 76f), CreamInk, 25f);
            var goMenuBtn = CreateHotelButton("GameOverMenuButton", goCard.transform, btnSlate, bodyFont, "MENU UTAMA", new Vector2(148f, -155f), new Vector2(250f, 76f), CreamInk, 23f);
            gameOverPanel.SetActive(false);

            // 8. Victory Panel
            var victoryPanel = CreateTiledFullPanel("VictoryPanel", canvasGo.transform, tileCarpet, new Color(0.86f, 0.78f, 0.68f, 0.94f), 1.4f);
            var vicCard = CreateAnimatedModal("VictoryModal", victoryPanel.transform, panelNavyBrass, new Vector2(740f, 560f));
            var vicBadge = CreateImage("VictoryTrophy", vicCard.transform, badgeVictory, new Vector2(160f, 160f), Color.white, false);
            vicBadge.rectTransform.anchoredPosition = new Vector2(0f, 155f);
            var vicTitle = CreateText("VictoryTitle", vicCard.transform, displayFont, "SELAMAT! KARYAWAN TETAP!", 34f, GoldHighlight, TextAlignmentOptions.Center);
            vicTitle.outlineWidth = 0.10f;
            vicTitle.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            vicTitle.rectTransform.sizeDelta = new Vector2(660f, 64f);
            var vicSub = CreateText("VictorySub", vicCard.transform, bodyFont, "Semua wave Grand Megah Hotel berhasil diselesaikan!", 21f, CreamInk, TextAlignmentOptions.Center);
            vicSub.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            vicSub.rectTransform.sizeDelta = new Vector2(600f, 50f);
            var playAgainBtn = CreateHotelButton("PlayAgainButton", vicCard.transform, btnGold, bodyFont, "MAIN LAGI", new Vector2(-150f, -155f), new Vector2(260f, 76f), DarkInk, 25f, false);
            var vicMenuBtn = CreateHotelButton("VictoryMenuButton", vicCard.transform, btnSlate, bodyFont, "MENU UTAMA", new Vector2(150f, -155f), new Vector2(260f, 76f), CreamInk, 23f);
            victoryPanel.SetActive(false);

            var outcomeUi = canvasGo.AddComponent<PauseAndOutcomeUI>();
            outcomeUi.Configure(mainMenu, introPanel, introText, pausePanel, gameOverPanel, victoryPanel, startBtn, resumeBtn, pauseMenuBtn, retryBtn, playAgainBtn, gm);
            outcomeUi.ConfigureExtraButtons(goMenuBtn, vicMenuBtn);

            // 9. Shift Summary Panel
            var summaryPanel = CreateTiledFullPanel("ShiftSummaryPanel", canvasGo.transform, tileNavy, new Color(1f, 1f, 1f, 0.92f), 1.5f);
            var sumModal = CreateAnimatedModal("SummaryModal", summaryPanel.transform, panelNavyBrass, new Vector2(940f, 710f));

            var sumTitle = CreateText("SummaryTitle", sumModal.transform, displayFont, "Wave 1 Selesai!", 42f, GoldHighlight, TextAlignmentOptions.Center);
            sumTitle.outlineWidth = 0.10f;
            sumTitle.rectTransform.anchoredPosition = new Vector2(0f, 258f);
            sumTitle.rectTransform.sizeDelta = new Vector2(760f, 64f);

            var sumStars = new UnityEngine.UI.Image[5];
            for (int i = 0; i < 5; i++)
            {
                sumStars[i] = CreateImage($"SummaryStar_{i}", sumModal.transform, starActive, new Vector2(52f, 52f), Color.white, false);
                sumStars[i].rectTransform.anchoredPosition = new Vector2(-120f + i * 60f, 188f);
            }

            var receiptFrame = CreateSlicedImage("ReceiptFrame", sumModal.transform, panelCream, new Vector2(760f, 316f), Color.white, false);
            receiptFrame.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            var receiptTiledBg = CreateTiledImage("ReceiptPaperTile", receiptFrame.transform, tileCream, new Vector2(698f, 258f), new Color(1f, 1f, 1f, 0.88f), 1.6f);
            receiptTiledBg.raycastTarget = false;

            var sumStats = CreateText("SummaryStats", receiptFrame.transform, numFont, "", 24f, DarkInk, TextAlignmentOptions.Center);
            sumStats.outlineWidth = 0f;
            sumStats.enableAutoSizing = true;
            sumStats.fontSizeMin = 17f;
            sumStats.fontSizeMax = 24f;
            sumStats.rectTransform.sizeDelta = new Vector2(676f, 236f);

            var sumContBtn = CreateHotelButton("ContinueButton", sumModal.transform, btnGold, bodyFont, "TOKO UPGRADE", new Vector2(0f, -242f), new Vector2(390f, 80f), DarkInk, 26f, false);
            var contUpgIcon = CreateImage("UpgradableIcon", sumContBtn.transform, iconUpgradable, new Vector2(40f, 40f), Color.white, false);
            contUpgIcon.rectTransform.anchoredPosition = new Vector2(-148f, 2f);
            var contLabel = sumContBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (contLabel != null) contLabel.rectTransform.anchoredPosition = new Vector2(18f, 3f);

            var summaryUi = canvasGo.AddComponent<ShiftSummaryUI>();
            summaryUi.Configure(summaryPanel, sumTitle, sumStats, sumContBtn, gm, eco);
            summaryUi.ConfigureVisuals(sumStars, starActive, starEmpty);
            summaryPanel.SetActive(false);

            // 10. Upgrade Shop Panel (4 cards x 5 pips + Upgradable Badge + Star Repair Bar + Next Wave CTA)
            var shopPanel = CreateTiledFullPanel("UpgradeShopPanel", canvasGo.transform, tileNavy, new Color(1f, 1f, 1f, 0.95f), 1.5f);
            var shopContainer = CreateEmptyRect("ShopContainer", shopPanel.transform, new Vector2(1780f, 960f));
            var shopAnim = shopContainer.gameObject.AddComponent<UIPanelAnimator>();
            shopContainer.gameObject.AddComponent<CanvasGroup>();
            shopAnim.Configure(UIPanelAnimator.AnimationMode.PopInOnEnable, shopContainer, shopContainer.GetComponent<CanvasGroup>());

            var shopHeaderBar = CreateSlicedImage("ShopHeader", shopContainer, barTopHud, new Vector2(1680f, 102f), Color.white, false);
            shopHeaderBar.rectTransform.anchoredPosition = new Vector2(0f, 400f);

            var shopUpgIcon = CreateImage("ShopUpgradableIcon", shopHeaderBar.transform, iconUpgradable, new Vector2(54f, 54f), Color.white, false);
            shopUpgIcon.rectTransform.anchoredPosition = new Vector2(-786f, 2f);

            var shopTitle = CreateText("ShopTitle", shopHeaderBar.transform, displayFont, "TOKO UPGRADE VALET", 38f, GoldHighlight, TextAlignmentOptions.MidlineLeft);
            shopTitle.outlineWidth = 0.10f;
            shopTitle.textWrappingMode = TextWrappingModes.NoWrap;
            shopTitle.rectTransform.anchoredPosition = new Vector2(-362f, 2f);
            shopTitle.rectTransform.sizeDelta = new Vector2(760f, 64f);

            var balPill = CreateSlicedImage("BalancePill", shopHeaderBar.transform, pillBadge, new Vector2(340f, 60f), new Color(0.14f, 0.19f, 0.27f, 1f), false);
            balPill.rectTransform.anchoredPosition = new Vector2(615f, 2f);
            var balCash = CreateImage("BalanceCashIcon", balPill.transform, iconCash, new Vector2(38f, 38f), Color.white, false);
            balCash.rectTransform.anchoredPosition = new Vector2(-120f, 0f);
            var balanceTxt = CreateText("BalanceText", balPill.transform, numFont, "Saldo: $0", 28f, EmeraldText, TextAlignmentOptions.MidlineLeft);
            balanceTxt.textWrappingMode = TextWrappingModes.NoWrap;
            balanceTxt.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            balanceTxt.rectTransform.sizeDelta = new Vector2(230f, 44f);

            var cardsRow = CreateEmptyRect("CardsRow", shopContainer, new Vector2(1700f, 470f));
            cardsRow.anchoredPosition = new Vector2(0f, 88f);
            var hlg = cardsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 32f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var cards = new UpgradeCardUI[4];
            var circleSpr = LoadSprite("Assets/2D/CircleSprite.png");
            for (int i = 0; i < 4; i++)
            {
                var cardImg = CreateSlicedImage($"UpgradeCard_{i}", cardsRow, cardSlate, new Vector2(396f, 462f), Color.white, false);

                var cIconRim = CreateImage("IconRim", cardImg.transform, circleSpr, new Vector2(106f, 106f), DarkInk, false);
                cIconRim.rectTransform.anchoredPosition = new Vector2(0f, 152f);
                var cIconFrame = CreateImage("IconSlot", cIconRim.transform, circleSpr, new Vector2(94f, 94f), CreamInk, false);
                var cIcon = CreateImage("UpgradeIcon", cIconFrame.transform, null, new Vector2(66f, 66f), Color.white, false);

                // Pulsing Upgradable indicator badge (top-right corner, active when affordable)
                var upgBadge = CreateImage("UpgradableBadge", cardImg.transform, iconUpgradable, new Vector2(46f, 46f), Color.white, false);
                upgBadge.rectTransform.anchoredPosition = new Vector2(146f, 184f);
                upgBadge.gameObject.AddComponent<UIPanelAnimator>().Configure(UIPanelAnimator.AnimationMode.ContinuousPulse, upgBadge.rectTransform);
                upgBadge.gameObject.SetActive(false);

                var cTitle = CreateText("Title", cardImg.transform, bodyFont, "Upgrade", 24f, GoldHighlight, TextAlignmentOptions.Center);
                cTitle.textWrappingMode = TextWrappingModes.NoWrap;
                cTitle.enableAutoSizing = true;
                cTitle.fontSizeMin = 17f;
                cTitle.fontSizeMax = 24f;
                cTitle.rectTransform.anchoredPosition = new Vector2(0f, 70f);
                cTitle.rectTransform.sizeDelta = new Vector2(346f, 42f);

                var cDesc = CreateText("Desc", cardImg.transform, bodyFont, "Description", 17f, CreamInk, TextAlignmentOptions.Center);
                cDesc.enableAutoSizing = true;
                cDesc.fontSizeMin = 13f;
                cDesc.fontSizeMax = 17f;
                cDesc.rectTransform.anchoredPosition = new Vector2(0f, 6f);
                cDesc.rectTransform.sizeDelta = new Vector2(340f, 82f);

                var cLv = CreateText("Level", cardImg.transform, numFont, "Lv 0/5", 22f, SkyMuted, TextAlignmentOptions.Center);
                cLv.textWrappingMode = TextWrappingModes.NoWrap;
                cLv.rectTransform.anchoredPosition = new Vector2(0f, -52f);
                cLv.rectTransform.sizeDelta = new Vector2(240f, 32f);

                var pips = new UnityEngine.UI.Image[5];
                for (int p = 0; p < 5; p++)
                {
                    var pipTrack = CreateSlicedImage($"PipTrack_{p}", cardImg.transform, progTrack, new Vector2(58f, 32f), Color.white, false);
                    pipTrack.rectTransform.anchoredPosition = new Vector2(-130f + p * 65f, -88f);
                    pips[p] = CreateSlicedImage("PipFill", pipTrack.transform, progFill, new Vector2(50f, 28f), GoldTrim, false);
                }

                var buyBtn = CreateHotelButton("BuyBtn", cardImg.transform, btnEmerald, numFont, "$8", new Vector2(0f, -158f), new Vector2(264f, 70f), CreamInk, 26f);
                buyBtn.GetComponent<UIInteractiveButton>()?.SetPlayErrorWhenDisabled(true);
                var priceTxt = buyBtn.GetComponentInChildren<TextMeshProUGUI>();

                var cardComp = cardImg.gameObject.AddComponent<UpgradeCardUI>();
                cardComp.Configure(cTitle, cDesc, cLv, priceTxt, buyBtn);
                cardComp.ConfigureVisuals(cIcon, pips, GoldTrim, new Color(0.16f, 0.20f, 0.27f, 0.9f));
                cardComp.ConfigureUpgradableBadge(upgBadge.gameObject);
                cards[i] = cardComp;
            }

            // Star Repair Bar (single unified bar — no duplicate small StarRepairStatusPill)
            var starRepairBar = CreateSlicedImage("StarRepairBar", shopContainer, barTopHud, new Vector2(720f, 84f), Color.white, false);
            starRepairBar.rectTransform.anchoredPosition = new Vector2(0f, -212f);
            var repairStarIcon = CreateImage("RepairStarIcon", starRepairBar.transform, starActive, new Vector2(44f, 44f), Color.white, false);
            repairStarIcon.rectTransform.anchoredPosition = new Vector2(-296f, 2f);
            var repairStatusTxt = CreateText("StarRepairStatus", starRepairBar.transform, numFont, "Bintang: 5/5", 26f, GoldHighlight, TextAlignmentOptions.MidlineLeft);
            repairStatusTxt.textWrappingMode = TextWrappingModes.NoWrap;
            repairStatusTxt.rectTransform.anchoredPosition = new Vector2(-148f, 2f);
            repairStatusTxt.rectTransform.sizeDelta = new Vector2(220f, 44f);
            var repairBtn = CreateHotelButton("StarRepairButton", starRepairBar.transform, btnCrimson, numFont, "+1 Bintang ($18)", new Vector2(174f, 2f), new Vector2(290f, 58f), CreamInk, 20f);
            repairBtn.GetComponent<UIInteractiveButton>()?.SetPlayErrorWhenDisabled(true);
            var repairPriceTxt = repairBtn.GetComponentInChildren<TextMeshProUGUI>();
            repairPriceTxt.textWrappingMode = TextWrappingModes.NoWrap;
            repairPriceTxt.enableAutoSizing = true;
            repairPriceTxt.fontSizeMin = 14f;
            repairPriceTxt.fontSizeMax = 20f;

            var nextShiftBtn = CreateHotelButton("NextShiftButton", shopContainer, btnGold, bodyFont, "LANJUT WAVE BERIKUTNYA", new Vector2(0f, -338f), new Vector2(510f, 86f), DarkInk, 26f, false);
            var shopUi = canvasGo.AddComponent<UpgradeShopUI>();
            shopUi.Configure(shopPanel, balanceTxt, cards, nextShiftBtn, gm, eco);
            shopUi.ConfigureStarRepair(repairBtn, repairPriceTxt, repairStatusTxt);
            shopPanel.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
        }

        private static void EnsureSingleEventSystem()
        {
            var systems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EventSystem primary = null;
            foreach (var es in systems)
            {
                if (primary == null) primary = es;
                else Object.DestroyImmediate(es.gameObject);
            }

            if (primary == null)
            {
                var go = new GameObject("EventSystem");
                primary = go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            else if (primary.GetComponent<InputSystemUIInputModule>() == null)
            {
                var legacy = primary.GetComponent<StandaloneInputModule>();
                if (legacy != null) Object.DestroyImmediate(legacy);
                primary.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static void DestroyExistingComponents<T>(GameObject go) where T : Component
        {
            foreach (var comp in go.GetComponents<T>())
                Object.DestroyImmediate(comp);
        }

        private static void BuildControlsStrip(Transform parent, Sprite keycapSprite, TMP_FontAsset keyFont, TMP_FontAsset descFont, float fontSize)
        {
            var items = new (string key, string desc, float x, float y)[]
            {
                ("WASD", "Jalan / Setir", -158f, 32f),
                ("SHIFT", "Sprint / Drift", 150f, 32f),
                ("E", "Kunci / Masuk", -158f, -32f),
                ("ESC", "Jeda", 150f, -32f)
            };

            foreach (var (key, desc, x, y) in items)
            {
                float keyW = key.Length >= 5 ? 104f : (key.Length >= 4 ? 98f : (key.Length >= 3 ? 82f : 56f));
                var cap = CreateSlicedImage($"Key_{key}", parent, keycapSprite, new Vector2(keyW, 54f), Color.white, false);
                cap.rectTransform.anchoredPosition = new Vector2(x - 68f, y);
                var kTxt = CreateText("K", cap.transform, keyFont, key, 16f, DarkInk, TextAlignmentOptions.Center);
                kTxt.outlineWidth = 0f;
                kTxt.textWrappingMode = TextWrappingModes.NoWrap;
                kTxt.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                kTxt.rectTransform.sizeDelta = new Vector2(keyW - 18f, 36f);

                var dTxt = CreateText($"Desc_{key}", parent, descFont, desc, fontSize, CreamInk, TextAlignmentOptions.MidlineLeft);
                dTxt.textWrappingMode = TextWrappingModes.NoWrap;
                dTxt.rectTransform.anchoredPosition = new Vector2(x + 64f, y);
                dTxt.rectTransform.sizeDelta = new Vector2(146f, 40f);
            }
        }

        private static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static GameObject CreateFullStretchEmpty(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return go;
        }

        private static GameObject CreateFullStretchPanel(string name, Transform parent, Sprite sprite, Color color, bool raycast)
        {
            var img = CreateImage(name, parent, sprite, Vector2.zero, color, raycast);
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.sizeDelta = Vector2.zero;
            return img.gameObject;
        }

        private static GameObject CreateTiledFullPanel(string name, Transform parent, Sprite tiledSprite, Color color, float ppuMultiplier)
        {
            var img = CreateTiledImage(name, parent, tiledSprite, Vector2.zero, color, ppuMultiplier);
            img.rectTransform.anchorMin = Vector2.zero;
            img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.sizeDelta = Vector2.zero;
            img.raycastTarget = true;
            return img.gameObject;
        }

        private static UnityEngine.UI.Image CreateTiledImage(string name, Transform parent, Sprite tiledSprite, Vector2 size, Color color, float ppuMultiplier)
        {
            var img = CreateImage(name, parent, tiledSprite, size, color, false);
            img.type = UnityEngine.UI.Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            return img;
        }

        private static UnityEngine.UI.Image CreateSlicedImage(string name, Transform parent, Sprite sprite, Vector2 size, Color color, bool raycast)
        {
            var img = CreateImage(name, parent, sprite, size, color, raycast);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        private static UnityEngine.UI.Image CreateAnimatedModal(string name, Transform parent, Sprite frameSprite, Vector2 size)
        {
            var modal = CreateSlicedImage(name, parent, frameSprite, size, Color.white, false);
            var cg = modal.gameObject.AddComponent<CanvasGroup>();
            var anim = modal.gameObject.AddComponent<UIPanelAnimator>();
            anim.Configure(UIPanelAnimator.AnimationMode.PopInOnEnable, modal.rectTransform, cg);
            return modal;
        }

        private static UnityEngine.UI.Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size, Color color, bool raycast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        private static RectTransform CreateEmptyRect(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = size;
            return rect;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, TMP_FontAsset font, string text, float fontSize, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            StyleTextOutline(tmp, 0.16f);
            tmp.rectTransform.sizeDelta = new Vector2(400f, 60f);
            return tmp;
        }

        private static void StyleTextOutline(TextMeshProUGUI tmp, float width)
        {
            if (tmp == null) return;
            tmp.outlineWidth = width;
            tmp.outlineColor = new Color32(24, 28, 34, 235);
        }

        private static UnityEngine.UI.Button CreateHotelButton(
            string name,
            Transform parent,
            Sprite sprite,
            TMP_FontAsset font,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Color textColor,
            float fontSize,
            bool darkOutline = true)
        {
            var img = CreateSlicedImage(name, parent, sprite, size, Color.white, true);
            img.rectTransform.anchoredPosition = anchoredPos;

            var btn = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.transition = UnityEngine.UI.Selectable.Transition.None;

            img.gameObject.AddComponent<UIInteractiveButton>();

            var txt = CreateText("Label", img.transform, font, label, fontSize, textColor, TextAlignmentOptions.Center);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.sizeDelta = new Vector2(-24f, 0f);
            txt.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            if (!darkOutline) txt.outlineWidth = 0f;

            return btn;
        }

        private static void SetAnchorPivotPos(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
        }
    }
}
