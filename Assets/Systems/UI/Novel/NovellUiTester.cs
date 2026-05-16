using System;
using System.Collections;
using CustomLogger;
using UnityEngine;

namespace Systems.UI.Novel
{
    public class NovellUiTester : MonoBehaviour
    {
        [Header("Цель тестирования")]
        [SerializeField] private NovellUiController _target;

        [Header("Тестовые ассеты (перетащите в инспектор)")]
        [SerializeField] private Sprite _testBackground;
        [SerializeField] private Sprite _testCharacter1;
        [SerializeField] private Sprite _testCharacter2;

        [Header("Настройки")]
        [SerializeField] private bool _runOnStart = false;
        [SerializeField] private float _stepDelay = 0.5f;

        public event Action OnTestStarted;
        public event Action OnTestFinished;
        public bool IsRunning => _testCoroutine != null;

        private Coroutine _testCoroutine;
        private bool _testPassed = true;
        private int _testsCompleted = 0;
        private int _testsFailed = 0;

        private void Start()
        {
            if (_runOnStart && _target != null)
                RunSelfTest();
        }

        public void SetTarget(NovellUiController target) => _target = target;

        [ContextMenu("Run Self-Test")]
        public void RunSelfTest()
        {
            if (_target == null)
            {
                CUL.LogError("[NovellUiTester] NovellUiController не назначен в инспекторе!");
                return;
            }

            if (_testCoroutine != null)
                StopCoroutine(_testCoroutine);

            _testPassed = true;
            _testsCompleted = 0;
            _testsFailed = 0;
            _testCoroutine = StartCoroutine(TestRoutine());
        }

        public void StopSelfTest()
        {
            if (_testCoroutine != null)
            {
                StopCoroutine(_testCoroutine);
                _testCoroutine = null;
                CUL.Log("[NovellUiTester] Тест остановлен пользователем.");
            }
        }

        private IEnumerator TestRoutine()
        {
            OnTestStarted?.Invoke();
            CUL.Success("========== NovellUI Self-Test Started ==========");

            yield return TestStep("UI Initialization", () =>
            {
                if (_target == null) throw new System.Exception("Target is null");
            });

            if (_testBackground != null)
            {
                yield return TestStep("Set Background", () => _target.SetBackground(_testBackground));
                yield return WaitSeconds(_stepDelay);
            }

            if (_testCharacter1 != null)
            {
                yield return TestStep("Set Solo Sprite", () => _target.SetSoloSprite(_testCharacter1, flipped: false, instant: true));
                yield return WaitSeconds(_stepDelay);

                yield return TestStep("Clear Solo Slot", () => _target.ClearSoloSlot(instant: true));
                yield return WaitSeconds(_stepDelay);
            }

            if (_testCharacter1 != null)
            {
                yield return TestStep("Set Character Slot 0", () => _target.SetCharacterSprite(0, _testCharacter1, horizontalOffset: 0, flipped: false, instant: true));
                yield return WaitSeconds(_stepDelay);
            }

            if (_testCharacter2 != null)
            {
                yield return TestStep("Set Character Slot 1", () => _target.SetCharacterSprite(1, _testCharacter2, horizontalOffset: 0, flipped: true, instant: true));
                yield return WaitSeconds(_stepDelay);
            }

            yield return TestStep("Focus On Character 0", () => _target.FocusOnCharacter(0));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Activate All Characters", () => _target.ActivateAllCharacters());
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Say Text", () => _target.Say("Тестовая строка для проверки печати.", "Тестер", Color.green, null));
            yield return WaitSeconds(1.0f);

            yield return TestStep("Skip Typing", () => _target.SkipTyping());
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Clear Speaker", () => _target.ClearSpeakerName());
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Show Options", () => _target.ShowOptions("Вариант А", "Вариант Б", "Вариант В"));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Clear Options", () => 
            {
                _target.HideOptionsPanel();
                _target.ClearAllOptions();
            });
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Set Blur", () => _target.SetBlur(true));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Remove Blur", () => _target.SetBlur(false));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Clear All Characters", () => _target.ClearAllCharacters());
            yield return TestStep("Clear Background", () => _target.ClearBackground());

            if (_testsFailed == 0)
                CUL.Success($"========== NovellUI Self-Test PASSED ({_testsCompleted} steps) ==========");
            else
                CUL.LogError($"========== NovellUI Self-Test FAILED ({_testsFailed}/{_testsCompleted} steps) ==========");

            _testCoroutine = null;
            OnTestFinished?.Invoke();
        }

        private IEnumerator TestStep(string name, System.Action action)
        {
            try
            {
                action?.Invoke();
                _testsCompleted++;
                CUL.Success($"[TEST PASS] {name}");
            }
            catch (System.Exception ex)
            {
                _testsFailed++;
                _testPassed = false;
                CUL.LogError($"[TEST FAIL] {name}: {ex.Message}");
            }
            yield return null;
        }

        private IEnumerator WaitSeconds(float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }
    }
}
