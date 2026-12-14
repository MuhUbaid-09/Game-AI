using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValetNgebut.Data;
using ValetNgebut.UI;

namespace ValetNgebut.Tests.EditMode
{
    public class UIAssetAndSetupTests
    {
        [Test]
        public void TiledSprites_UseRepeatWrapMode_FullRectMesh_AndZeroBorder()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/2D/UI/Tiled" });
            Assert.GreaterOrEqual(guids.Length, 3, "Expected at least 3 tiled UI textures.");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"Missing TextureImporter for {path}");
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
                Assert.AreEqual(TextureWrapMode.Repeat, importer.wrapMode, $"Tiled texture must use Repeat wrapMode: {path}");
                Assert.AreEqual(Vector4.zero, importer.spriteBorder, $"Tiled texture should have zero 9-slice border: {path}");

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, $"Tiled texture must use FullRect mesh: {path}");
            }
        }

        [Test]
        public void FrameSprites_UseFullRectMesh_AndNonZeroNineSliceBorders()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/2D/UI/Frames" });
            Assert.GreaterOrEqual(guids.Length, 10, "Expected modular 9-slice frame textures.");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"Missing TextureImporter for {path}");
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
                Assert.AreNotEqual(Vector4.zero, importer.spriteBorder, $"Frame sprite must define 9-slice border: {path}");

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, $"Frame sprite should use FullRect mesh: {path}");
            }
        }

        [Test]
        public void UpgradeAssets_HaveAssignedCustomIcons()
        {
            string[] upgradePaths =
            {
                "Assets/Data/Upgrade_Speed.asset",
                "Assets/Data/Upgrade_Handling.asset",
                "Assets/Data/Upgrade_Mood.asset",
                "Assets/Data/Upgrade_Tip.asset"
            };

            foreach (string path in upgradePaths)
            {
                var upg = AssetDatabase.LoadAssetAtPath<UpgradeDataSO>(path);
                Assert.IsNotNull(upg, $"Missing UpgradeDataSO at {path}");
                Assert.IsNotNull(upg.icon, $"Upgrade icon is not assigned on {path}");
            }
        }

        [Test]
        public void MainGameScene_HasTiledBackdrops_AndInteractiveButtons()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainGame.unity", OpenSceneMode.Additive);
            try
            {
                var canvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "MainCanvas");
                Assert.IsNotNull(canvas, "MainCanvas must exist in MainGame.unity");

                var tiledImages = canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                    .Where(i => i.type == UnityEngine.UI.Image.Type.Tiled)
                    .ToArray();
                Assert.GreaterOrEqual(tiledImages.Length, 3, "Expected Tiled Image backgrounds on MainCanvas panels.");

                var buttons = canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                Assert.GreaterOrEqual(buttons.Length, 11, "Expected interactive UI buttons on MainCanvas.");
                foreach (var btn in buttons)
                {
                    Assert.IsNotNull(btn.GetComponent<UIInteractiveButton>(), $"Button '{btn.name}' is missing UIInteractiveButton.");
                }

                // Every 9-sliced Image must be at least as wide/tall as its left+right and bottom+top sprite borders
                var slicedImages = canvas.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                    .Where(i => i.type == UnityEngine.UI.Image.Type.Sliced && i.sprite != null)
                    .ToArray();
                foreach (var img in slicedImages)
                {
                    Vector4 b = img.sprite.border;
                    Vector2 sz = img.rectTransform.rect.size;
                    if (sz.x > 0f && sz.y > 0f)
                    {
                        Assert.GreaterOrEqual(sz.x + 0.5f, b.x + b.z, $"Sliced Image '{img.name}' width {sz.x} < border L+R {b.x + b.z}");
                        Assert.GreaterOrEqual(sz.y + 0.5f, b.y + b.w, $"Sliced Image '{img.name}' height {sz.y} < border B+T {b.y + b.w}");
                    }
                }

                // All core UI panels must exist (prevents stripped MainCanvas regressions)
                string[] requiredPanels =
                {
                    "HUDPanel", "MainMenuPanel", "ShiftIntroPanel", "PausePanel",
                    "ShiftSummaryPanel", "UpgradeShopPanel", "GameOverPanel", "VictoryPanel"
                };
                foreach (string panelName in requiredPanels)
                {
                    Assert.IsNotNull(canvas.transform.Find(panelName), $"MainCanvas is missing required panel: {panelName}");
                }

                // StarRepairBar must exist with NO duplicate small StarRepairStatusPill
                var repairBar = canvas.transform.Find("UpgradeShopPanel/ShopContainer/StarRepairBar");
                Assert.IsNotNull(repairBar, "UpgradeShopPanel must include StarRepairBar.");
                Assert.IsNull(canvas.transform.Find("UpgradeShopPanel/ShopContainer/StarRepairStatusPill"),
                    "Duplicate StarRepairStatusPill must not exist alongside StarRepairBar.");

                // StarRepairButton & 5-pip upgrade cards must be present
                var starRepairBtn = canvas.GetComponentsInChildren<UnityEngine.UI.Button>(true)
                    .FirstOrDefault(b => b.name == "StarRepairButton");
                Assert.IsNotNull(starRepairBtn, "UpgradeShopPanel must include StarRepairButton.");

                var card0 = canvas.GetComponentsInChildren<UpgradeCardUI>(true).FirstOrDefault();
                Assert.IsNotNull(card0, "UpgradeShopPanel must include UpgradeCardUI.");
                Assert.IsNotNull(card0.transform.Find("PipTrack_4"), "UpgradeCardUI must support 5 level pips.");
                Assert.IsNotNull(card0.transform.Find("UpgradableBadge"), "UpgradeCardUI must include UpgradableBadge icon.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void CarPrefabs_HaveExtendedCollisionImmunity()
        {
            string[] carPrefabs =
            {
                "Assets/Prefabs/CityCar.prefab",
                "Assets/Prefabs/SportCar.prefab",
                "Assets/Prefabs/SUVCar.prefab"
            };
            foreach (string path in carPrefabs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go, $"Missing car prefab: {path}");
                var dmg = go.GetComponent<ValetNgebut.Entities.CarDamageHandler>();
                Assert.IsNotNull(dmg, $"Missing CarDamageHandler on {path}");
                Assert.GreaterOrEqual(dmg.HitCooldownSeconds, 2.0f, $"Collision immunity cooldown should be >= 2.0s on {path}");
            }
        }

        [Test]
        public void CustomGoogleTmpFonts_AreGeneratedWithScaleOne_AndStaticAtlas()
        {
            string[] fontPaths =
            {
                "Assets/UI/Fonts/Limelight-Regular SDF.asset",
                "Assets/UI/Fonts/PlusJakartaSans-Bold SDF.asset",
                "Assets/UI/Fonts/SpaceGrotesk-Bold SDF.asset"
            };

            foreach (string path in fontPaths)
            {
                var fa = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(path);
                Assert.IsNotNull(fa, $"Missing custom TMP_FontAsset at {path}");
                Assert.AreEqual(1f, fa.faceInfo.scale, 0.001f, $"Font scale must be 1.0 on {path}");
                Assert.AreEqual(TMPro.AtlasPopulationMode.Static, fa.atlasPopulationMode, $"Main UI font should be Static: {path}");
                Assert.IsNotNull(fa.atlasTexture, $"Missing atlas texture on {path}");
            }
        }
    }
}
