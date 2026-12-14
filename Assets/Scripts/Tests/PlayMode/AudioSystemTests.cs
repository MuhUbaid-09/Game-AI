using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Entities;
using ValetNgebut.UI;

namespace ValetNgebut.Tests.PlayMode
{
    public class AudioSystemTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            _root = new GameObject("AudioSystemTestsRoot");
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            Object.Destroy(_root);
        }

        [UnityTest]
        public IEnumerator AudioManager_PreservesRushHourBgmAcrossPause_AndStopsVehicleLoopsOnPause()
        {
            var menuClip = AudioClip.Create("Menu", 2048, 1, 22050, false);
            var normalClip = AudioClip.Create("Normal", 2048, 1, 22050, false);
            var rushClip = AudioClip.Create("Rush", 2048, 1, 22050, false);
            var engineClip = AudioClip.Create("Engine", 2048, 1, 22050, false);
            var screechClip = AudioClip.Create("Screech", 2048, 1, 22050, false);

            var bgmSrc = _root.AddComponent<AudioSource>();
            var sfxSrc = _root.AddComponent<AudioSource>();
            var uiSrc = _root.AddComponent<AudioSource>();
            var engSrc = _root.AddComponent<AudioSource>();
            var scrSrc = _root.AddComponent<AudioSource>();

            var am = _root.AddComponent<AudioManager>();
            // Wire via Reflection/Unity test helper isn't needed if we check via GameObject AudioSources:
            // Set private serialized fields using JsonUtility or reflection for PlayMode test isolation
            SetPrivateField(am, "bgmSource", bgmSrc);
            SetPrivateField(am, "sfxSource", sfxSrc);
            SetPrivateField(am, "uiSfxSource", uiSrc);
            SetPrivateField(am, "engineSource", engSrc);
            SetPrivateField(am, "screechSource", scrSrc);
            SetPrivateField(am, "menuBgm", menuClip);
            SetPrivateField(am, "gameplayBgm", normalClip);
            SetPrivateField(am, "rushHourBgm", rushClip);
            SetPrivateField(am, "engineLoopClip", engineClip);
            SetPrivateField(am, "tireScreechClip", screechClip);

            yield return null;

            GameEvents.RaiseGameStateChanged(GameState.ShiftActive);
            yield return null;
            Assert.AreEqual(normalClip, bgmSrc.clip);

            GameEvents.RaiseRushHourStarted();
            // Advance a few frames for fade-out + switch
            for (int i = 0; i < 40 && bgmSrc.clip != rushClip; i++)
                yield return null;
            Assert.AreEqual(rushClip, bgmSrc.clip, "Rush Hour must switch BGM to rushHourBgm.");

            // Drive & drift telemetry active
            GameEvents.RaiseVehicleAudioUpdated(true, 0.8f, true, CarType.Sport);
            yield return null;
            Assert.IsTrue(engSrc.isPlaying, "Engine loop must play while player drives in ShiftActive.");
            Assert.IsTrue(scrSrc.isPlaying, "Tire screech loop must play while drifting in ShiftActive.");

            // Pause -> vehicle loops stop, RushHour clip stays
            GameEvents.RaiseGameStateChanged(GameState.Paused);
            yield return null;
            Assert.IsFalse(engSrc.isPlaying, "Engine loop must stop immediately when Paused.");
            Assert.IsFalse(scrSrc.isPlaying, "Screech loop must stop immediately when Paused.");
            Assert.AreEqual(rushClip, bgmSrc.clip, "Paused state must keep rushHourBgm loaded.");

            // Resume -> must remain rushHourBgm (not revert to normalClip)
            GameEvents.RaiseGameStateChanged(GameState.ShiftActive);
            yield return null;
            Assert.AreEqual(rushClip, bgmSrc.clip, "Resuming from Pause during Rush Hour must preserve rushHourBgm.");

            Object.DestroyImmediate(menuClip);
            Object.DestroyImmediate(normalClip);
            Object.DestroyImmediate(rushClip);
            Object.DestroyImmediate(engineClip);
            Object.DestroyImmediate(screechClip);
        }

        [Test]
        public void CarDamageHandler_EmitsLightAndHeavyCrashKeys()
        {
            var emitted = new List<string>();
            System.Action<string> listener = k => emitted.Add(k);
            GameEvents.OnAudioSfxRequested += listener;

            try
            {
                var carGo = new GameObject("DamageAudioCar");
                carGo.transform.SetParent(_root.transform);
                carGo.AddComponent<CarStateMachine>();
                var dmg = carGo.AddComponent<CarDamageHandler>();

                int wallLayer = LayerMask.NameToLayer("WallPillar");
                if (wallLayer < 0) wallLayer = 0;

                Assert.IsTrue(dmg.ApplyCollisionHit(wallLayer, 1.0f));
                Assert.AreEqual("CrashLight", emitted[emitted.Count - 1]);

                // Reset cooldown by calling ResetHealth()
                dmg.ResetHealth();
                Assert.IsTrue(dmg.ApplyCollisionHit(wallLayer, 4.0f));
                Assert.AreEqual("CrashHeavy", emitted[emitted.Count - 1]);
            }
            finally
            {
                GameEvents.OnAudioSfxRequested -= listener;
            }
        }

        [Test]
        public void UIInteractiveButton_EmitsUIError_OnlyWhenConfiguredAndDisabled()
        {
            var emitted = new List<string>();
            System.Action<string> listener = k => emitted.Add(k);
            GameEvents.OnAudioSfxRequested += listener;

            try
            {
                var btnGo = new GameObject("ShopBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(UIInteractiveButton));
                btnGo.transform.SetParent(_root.transform);
                var btn = btnGo.GetComponent<Button>();
                var interactive = btnGo.GetComponent<UIInteractiveButton>();
                btn.interactable = false;

                var pointer = new PointerEventData(EventSystem.current);
                interactive.OnPointerClick(pointer);
                Assert.AreEqual(0, emitted.Count, "Default UIInteractiveButton must not emit UIError.");

                interactive.SetPlayErrorWhenDisabled(true);
                interactive.OnPointerClick(pointer);
                Assert.AreEqual(1, emitted.Count);
                Assert.AreEqual("UIError", emitted[0]);
            }
            finally
            {
                GameEvents.OnAudioSfxRequested -= listener;
            }
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
