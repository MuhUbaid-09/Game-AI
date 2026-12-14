using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ValetNgebut.Core;
using ValetNgebut.Data;
using ValetNgebut.Input;

namespace ValetNgebut.Tests.PlayMode
{
    public class ShiftProgressionTests
    {
        private GameObject _root;
        private GameManager _gameManager;
        private EconomyManager _economy;
        private ShiftManager _shiftManager;
        private GameInputReader _input;
        private ShiftConfigSO[] _shifts;
        private EconomyConfigSO _ecoCfg;

        [SetUp]
        public void SetUp()
        {
            GameEvents.ClearAll();
            _root = new GameObject("ProgressionRoot");
            _input = _root.AddComponent<GameInputReader>();
            _ecoCfg = ScriptableObject.CreateInstance<EconomyConfigSO>();
            _economy = _root.AddComponent<EconomyManager>();
            _economy.Configure(_ecoCfg, null);

            _shiftManager = _root.AddComponent<ShiftManager>();
            _gameManager = _root.AddComponent<GameManager>();
            _gameManager.SetShiftIntroDurationForTest(0.03f);

            _shifts = new ShiftConfigSO[3];
            for (int i = 0; i < 3; i++)
            {
                _shifts[i] = ScriptableObject.CreateInstance<ShiftConfigSO>();
                _shifts[i].shiftId = i + 1;
                _shifts[i].shiftName = $"Wave {i + 1}";
                _shifts[i].totalGuests = 2;
                _shifts[i].rushHourTriggerRatio = 0.5f;
                _shifts[i].spawnIntervalMin = 0.05f;
                _shifts[i].spawnIntervalMax = 0.05f;
                _shifts[i].npcTrafficActive = true;
                _shifts[i].rainFrictionPenalty = i == 2 ? 0.12f : 0f;
            }

            _gameManager.Configure(_shifts, _economy, _shiftManager, _input);
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.ClearAll();
            Object.Destroy(_root);
            Object.DestroyImmediate(_ecoCfg);
            for (int i = 0; i < _shifts.Length; i++) Object.DestroyImmediate(_shifts[i]);
        }

        private IEnumerator WaitUntilState(GameState target, float timeout = 2.0f)
        {
            float elapsed = 0f;
            while (_gameManager.CurrentState != target && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(target, _gameManager.CurrentState);
        }

        private void ResolveWholeWave(int guestCount)
        {
            for (int i = 0; i < guestCount; i++)
                _shiftManager.NotifyGuestSpawned();
            Assert.AreEqual(GameState.ShiftActive, _gameManager.CurrentState, "Wave must stay active until spawned guests are resolved.");
            for (int i = 0; i < guestCount; i++)
                _shiftManager.NotifyGuestResolved();
        }

        [UnityTest]
        public IEnumerator EndlessWaves_QuotaCompletion_StarCarryOver_AndZeroStarsToGameOver()
        {
            yield return null; // Allow Start() -> MainMenu
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);

            // Wave 1
            _gameManager.StartNewGame();
            yield return WaitUntilState(GameState.ShiftActive);
            Assert.AreEqual(1, _gameManager.CurrentWaveNumber);

            // Lose 1 Star and earn enough money for Star Repair ($18)
            _economy.DeductStar("Wave 1 Mistake", Vector3.zero);
            for (int i = 0; i < 3; i++)
                _economy.AwardPickUpTip(GuestType.Normal, 100f, Vector3.zero, 0f, false); // +$7 each = $21
            Assert.AreEqual(4, _economy.Stars);

            ResolveWholeWave(2);
            yield return WaitUntilState(GameState.ShiftSummary);

            _gameManager.OpenUpgradeShop();
            Assert.AreEqual(GameState.UpgradeShop, _gameManager.CurrentState);

            // Buy Star Repair back to 5 Stars
            Assert.IsTrue(_economy.TryPurchaseStarRepair());
            Assert.AreEqual(5, _economy.Stars);

            // Wave 2 (verify Stars carry over if lost)
            _gameManager.StartNextShift();
            yield return WaitUntilState(GameState.ShiftActive);
            Assert.AreEqual(2, _gameManager.CurrentWaveNumber);
            _economy.DeductStar("Wave 2 Mistake", Vector3.zero);
            ResolveWholeWave(2);
            yield return WaitUntilState(GameState.ShiftSummary);

            _gameManager.OpenUpgradeShop();
            Assert.AreEqual(GameState.UpgradeShop, _gameManager.CurrentState);

            // Wave 3 (rainFrictionPenalty = 0.12f, Stars still 4 from Wave 2)
            _gameManager.StartNextShift();
            yield return WaitUntilState(GameState.ShiftActive);
            Assert.AreEqual(4, _economy.Stars, "Stars must carry over into Wave 3.");
            Assert.AreEqual(0.12f, _shiftManager.ActiveShift.rainFrictionPenalty, 0.001f);
            ResolveWholeWave(2);
            yield return WaitUntilState(GameState.ShiftSummary);

            // Completing Wave 3 opens Shop and proceeds to procedural Wave 4 (no Victory cutoff)
            _gameManager.OpenUpgradeShop();
            Assert.AreEqual(GameState.UpgradeShop, _gameManager.CurrentState);

            _gameManager.StartNextShift();
            yield return WaitUntilState(GameState.ShiftActive);
            Assert.AreEqual(4, _gameManager.CurrentWaveNumber);
            Assert.IsTrue(_shiftManager.ActiveShift.npcTrafficActive);
            Assert.AreEqual(11, _shiftManager.TotalGuestsInWave); // 5 + (4-1)*2

            // Lose remaining 4 stars -> GameOver
            for (int i = 0; i < 4; i++)
                _economy.DeductStar("TestFail", Vector3.zero);

            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState);
        }
    }
}
