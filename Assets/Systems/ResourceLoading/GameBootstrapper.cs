using System;
using CustomLogger;
using Systems.Core.Addressables;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Systems.ResourceLoading
{
    /// <summary>
    /// Главный дирижер проекта. 
    /// Должен быть только в первой сцене (Boot).
    /// Инициализирует инфраструктуру и загружает игровую сцену.
    /// </summary>
    public class GameBootstrapper : MonoBehaviour
    {
        [Header("Настройки загрузки")]
        [Tooltip("Перетяни сюда адресную ссылку на сцену, которую нужно открыть после инициализации.")]
        [SerializeField] private AssetReference nextScene;

        private async void Start()
        {
            CUL.Log("=== НАЧАЛО ГЛОБАЛЬНОЙ ИНИЦИАЛИЗАЦИИ ===");

            try
            {
                // ШАГ 1: Инициализируем кэш ассетов (Низкий уровень)
                // Без этого не будут работать Addressables и поиск по GUID
                if (ProjectAssetCache.Instance != null)
                {
                    await ProjectAssetCache.Instance.InitializeAsync();
                    CUL.Log("[Bootstrapper] 1/2: ProjectAssetCache готов.");
                }
                else
                {
                    throw new Exception("Не удалось найти или создать ProjectAssetCache!");
                }

                // ШАГ 2: Создаём ResourceLoadingSystem (DontDestroyOnLoad)
                // Он сам инициализируется в GameDirector
                var rls = ResourceLoadingSystem.Instance;
                if (rls != null)
                {
                    CUL.Log("[Bootstrapper] 2/2: ResourceLoadingSystem создан.");
                }
                else
                {
                    throw new Exception("Не удалось создать ResourceLoadingSystem!");
                }

                // ШАГ 3: Загрузка основной сцены
                if (nextScene != null && nextScene.RuntimeKeyIsValid())
                {
                    CUL.Success("[Bootstrapper] Все системы готовы. Переход к игровой сцене...");
                    await Addressables.LoadSceneAsync(nextScene).Task;
                    // Сцена загружена, GameDirector на ней возьмёт управление
                    Destroy(gameObject);
                }
                else
                {
                    CUL.LogError("[Bootstrapper] Сцена для загрузки не назначена в инспекторе (поле Next Scene)!");
                }
            }
            catch (Exception e)
            {
                CUL.LogError($"[Bootstrapper] КРИТИЧЕСКАЯ ОШИБКА: {e.Message}\n{e.StackTrace}");
            }
        }
    }
}