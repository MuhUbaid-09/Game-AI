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
            _gameManager.SetShiftIntroDurationForTest(0.05f);

            _shifts = new ShiftConfigSO[3];
            for (int i = 0; i < 3; i++)
            {
                _shifts[i] = ScriptableObject.CreateInstance<ShiftConfigSO>();
                _shifts[i].shiftId = i + 1;
                _shifts[i].shiftName = $"Shift {i + 1}";
                _shifts[i].durationSec = 0.08f;
                _shifts[i].rushHourRemainingSec = 0.04f;
                _shifts[i].rainFrictionPenalty = i == 2 ? 0.15f : 0f;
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

        [UnityTest]
        public IEnumerator Shift1To3ToVictory_AndZeroStarsToGameOver()
        {
            yield return null; // Allow Start() -> MainMenu
            Assert.AreEqual(GameState.MainMenu, _gameManager.CurrentState);

            // Shift 1
            _gameManager.StartNewGame();
            Assert.AreEqual(GameState.ShiftIntro, _gameManager.CurrentState);
            yield return WaitUntilState(GameState.ShiftSummary);

            _gameManager.OpenUpgradeShop();
            Assert.AreEqual(GameState.UpgradeShop, _gameManager.CurrentState);

            // Shift 2
            _gameManager.StartNextShift();
            yield return WaitUntilState(GameState.ShiftSummary);

            // Shift 3 (rainFrictionPenalty = 0.15f)
            _gameManager.StartNextShift();
            yield return WaitUntilState(GameState.ShiftActive);
            Assert.AreEqual(0.15f, _shiftManager.ActiveShift.rainFrictionPenalty, 0.001f);

            yield return WaitUntilState(GameState.ShiftSummary);

            // Completing Shift 3 summary leads to Victory
            _gameManager.OpenUpgradeShop();
            Assert.AreEqual(GameState.Victory, _gameManager.CurrentState);

            // Restart and lose all 5 stars -> GameOver
            _gameManager.StartNewGame();
            yield return WaitUntilState(GameState.ShiftActive);
            for (int i = 0; i < 5; i++)
                _economy.DeductStar("TestFail", Vector3.zero);

            Assert.AreEqual(GameState.GameOver, _gameManager.CurrentState);
        }
    }
}
