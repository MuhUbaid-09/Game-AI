using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ValetNgebut.Core;

namespace ValetNgebut.Tests.EditMode
{
    public class AudioSetupTests
    {
        [Test]
        public void All16AudioClips_Exist_AndBgmUsesStreaming()
        {
            string[] bgmPaths =
            {
                "Assets/Audio/BGM/BGM_MainMenu_Lounge.ogg",
                "Assets/Audio/BGM/BGM_Gameplay_Normal.ogg",
                "Assets/Audio/BGM/BGM_Gameplay_RushHour.ogg"
            };

            foreach (string path in bgmPaths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.IsNotNull(clip, $"Missing BGM clip: {path}");
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert.IsNotNull(importer, $"Missing AudioImporter: {path}");
                Assert.AreEqual(AudioClipLoadType.Streaming, importer.defaultSampleSettings.loadType, $"BGM should stream: {path}");
                Assert.IsTrue(importer.loadInBackground, $"BGM should load in background: {path}");
            }

            string[] sfxPaths =
            {
                "Assets/Audio/SFX/Gameplay/SFX_Key_Pickup.ogg",
                "Assets/Audio/SFX/Gameplay/SFX_Park_Success.ogg",
                "Assets/Audio/SFX/Gameplay/SFX_Rating_Down.ogg",
                "Assets/Audio/SFX/Gameplay/SFX_Shift_Bell.ogg",
                "Assets/Audio/SFX/Gameplay/SFX_Tip_CashRegister.ogg",
                "Assets/Audio/SFX/UI/SFX_UI_Click.ogg",
                "Assets/Audio/SFX/UI/SFX_UI_Error.ogg",
                "Assets/Audio/SFX/UI/SFX_UI_Upgrade.ogg",
                "Assets/Audio/SFX/Vehicle/SFX_Car_Crash_Heavy.ogg",
                "Assets/Audio/SFX/Vehicle/SFX_Car_Crash_Light.ogg",
                "Assets/Audio/SFX/Vehicle/SFX_Car_Engine_Loop.ogg",
                "Assets/Audio/SFX/Vehicle/SFX_Car_Horn_Angry.ogg",
                "Assets/Audio/SFX/Vehicle/SFX_Car_TireScreech.ogg"
            };

            foreach (string path in sfxPaths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.IsNotNull(clip, $"Missing SFX clip: {path}");
            }
        }

        [Test]
        public void MainGameScene_AudioManager_HasAllClipsWired_AndSingleAudioListener()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainGame.unity", OpenSceneMode.Additive);
            try
            {
                var listeners = scene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<AudioListener>(true))
                    .ToArray();
                Assert.AreEqual(1, listeners.Length, "MainGame.unity must have exactly one AudioListener.");

                var audioManager = scene.GetRootGameObjects()
                    .SelectMany(g => g.GetComponentsInChildren<AudioManager>(true))
                    .FirstOrDefault();
                Assert.IsNotNull(audioManager, "MainGame.unity must include an AudioManager.");

                var so = new SerializedObject(audioManager);
                Assert.IsNotNull(so.FindProperty("menuBgm").objectReferenceValue, "menuBgm is unassigned.");
                Assert.IsNotNull(so.FindProperty("gameplayBgm").objectReferenceValue, "gameplayBgm is unassigned.");
                Assert.IsNotNull(so.FindProperty("rushHourBgm").objectReferenceValue, "rushHourBgm is unassigned.");
                Assert.IsNotNull(so.FindProperty("engineLoopClip").objectReferenceValue, "engineLoopClip is unassigned.");
                Assert.IsNotNull(so.FindProperty("tireScreechClip").objectReferenceValue, "tireScreechClip is unassigned.");

                var entries = so.FindProperty("sfxEntries");
                var wired = new Dictionary<string, AudioClip>();
                for (int i = 0; i < entries.arraySize; i++)
                {
                    var elem = entries.GetArrayElementAtIndex(i);
                    string key = elem.FindPropertyRelative("key").stringValue;
                    var clip = elem.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                    if (!string.IsNullOrEmpty(key))
                        wired[key] = clip;
                }

                string[] expectedKeys =
                {
                    "KeyPickup", "ParkClink", "TipKaching", "StarLost",
                    "ShiftStartBell", "RushHourBell", "ShiftEndBell",
                    "UIClick", "UIError", "UpgradeBuy",
                    "CrashHeavy", "CrashLight", "Crash", "NPCHonk"
                };

                foreach (string key in expectedKeys)
                {
                    Assert.IsTrue(wired.ContainsKey(key), $"Missing sfxEntry key '{key}' on AudioManager.");
                    Assert.IsNotNull(wired[key], $"Clip is null for sfxEntry '{key}' on AudioManager.");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
