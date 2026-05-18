using System;
using System.Collections;
using CustomLogger;
using UnityEngine;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Self-test компонент для ChatUI. Аналог NovellUiTester.
    /// Проверяет все публичные методы ChatUIController.
    /// </summary>
    public class ChatUiTester : MonoBehaviour
    {
        [Header("Цель тестирования")]
        [SerializeField] private ChatUIController _target;

        [Header("Тестовые ассеты (перетащите в инспектор)")]
        [SerializeField] private Sprite _testAvatar;
        [SerializeField] private Sprite _testImage;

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

        public void SetTarget(ChatUIController target) => _target = target;

        [ContextMenu("Run Self-Test")]
        public void RunSelfTest()
        {
            if (_target == null)
            {
                CUL.LogError("[ChatUiTester] ChatUIController не назначен в инспекторе!");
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
                CUL.Log("[ChatUiTester] Тест остановлен пользователем.");
            }
        }

        private IEnumerator TestRoutine()
        {
            OnTestStarted?.Invoke();
            CUL.Success("========== ChatUI Self-Test Started ==========");

            yield return TestStep("UI Initialization", () =>
            {
                if (_target == null) throw new System.Exception("Target is null");
            });

            yield return TestStep("Clear All Messages", () => _target.ClearAllMessages());
            yield return WaitSeconds(_stepDelay);

            if (_testAvatar != null)
            {
                yield return TestStep("Send Income Message", () =>
                    _target.SendIncomeMessage("Тестовое входящее сообщение.", "Тестер", _testAvatar, 0));
                yield return WaitSeconds(_stepDelay);

                yield return TestStep("Send User Message", () =>
                    _target.SendUserMessage("Тестовый ответ пользователя.", 0));
                yield return WaitSeconds(_stepDelay);
            }

            if (_testImage != null && _testAvatar != null)
            {
                yield return TestStep("Send Income Image", () =>
                    _target.SendIncomeMessageImage(_testImage, "Тестер", _testAvatar, 0));
                yield return WaitSeconds(_stepDelay);
            }

            yield return TestStep("Show Options", () =>
                _target.ShowOptions("Вариант А", "Вариант Б", "Вариант В"));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Hide Options Panel", () => _target.HideOptionsPanel());
            yield return TestStep("Clear All Options", () => _target.ClearAllOptions());
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Set Blur", () => _target.SetBlur(true));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Remove Blur", () => _target.SetBlur(false));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Set Advance Input Enabled", () => _target.SetAdvanceInputEnabled(true));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Set Advance Input Disabled", () => _target.SetAdvanceInputEnabled(false));
            yield return WaitSeconds(_stepDelay);

            yield return TestStep("Clear All Messages (Final)", () => _target.ClearAllMessages());

            if (_testsFailed == 0)
                CUL.Success($"========== ChatUI Self-Test PASSED ({_testsCompleted} steps) ==========");
            else
                CUL.LogError($"========== ChatUI Self-Test FAILED ({_testsFailed}/{_testsCompleted} steps) ==========");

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
