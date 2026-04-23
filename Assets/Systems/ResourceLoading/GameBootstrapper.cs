using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets; // Для AssetReference
using UnityEngine.SceneManagement;

/// <summary>
/// Главный дирижер проекта. 
/// Должен быть только в первой сцене (Boot).
/// </summary>
public class GameBootstrapper : MonoBehaviour
{
    [Header("Настройки загрузки")]
    [Tooltip("Перетяни сюда адресную ссылку на сцену, которую нужно открыть после инициализации.")]
    [SerializeField] private AssetReference nextScene;

    private async void Start()
    {
        Debug.Log("[Bootstrapper] === НАЧАЛО ГЛОБАЛЬНОЙ ИНИЦИАЛИЗАЦИИ ===");

        try
        {
            // ШАГ 1: Инициализируем кэш ассетов (Низкий уровень)
            // Без этого не будут работать Addressables и поиск по GUID
            if (ProjectAssetCache.Instance != null)
            {
                await ProjectAssetCache.Instance.InitializeAsync();
                Debug.Log("[Bootstrapper] 1/3: ProjectAssetCache готов.");
            }
            else
            {
                throw new Exception("Не удалось найти или создать ProjectAssetCache!");
            }

            // ШАГ 2: Глобальные настройки (Middleware уровень)
            // Подгружаем конфиги диалогов (RequireButtonPress и прочее)
            if (DialogueGlobalSettings.Instance != null)
            {
                DialogueGlobalSettings.Instance.LoadSettings();
                Debug.Log("[Bootstrapper] 2/3: DialogueGlobalSettings загружены.");
            }

            // ШАГ 3: Менеджер персонажей (Уровень данных)
            // Индексируем всех персонажей, которые лежат в кэше
            if (CharacterManager.Instance != null)
            {
                await CharacterManager.Instance.InitializeAsync();
                Debug.Log("[Bootstrapper] 3/3: CharacterManager проиндексирован.");
            }

            // ШАГ 4: Загрузка основной сцены
            if (nextScene != null && nextScene.RuntimeKeyIsValid())
            {
                Debug.Log("[Bootstrapper] Все системы готовы. Переход к игровой сцене...");
                await Addressables.LoadSceneAsync(nextScene).Task;
            }
            else
            {
                Debug.LogError("[Bootstrapper] Сцена для загрузки не назначена в инспекторе (поле Next Scene)!");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[Bootstrapper] КРИТИЧЕСКАЯ ОШИБКА: {e.Message}\n{e.StackTrace}");
            // Здесь игра остановится, и ты сразу увидишь в консоли, где именно произошел сбой
        }
    }
}