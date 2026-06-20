using System;
using System.Threading.Tasks;
using CustomLogger;
using Systems.Core.Addressables;
using Systems.ResourceLoading;
using UnityEngine;
using UnityEngine.AddressableAssets;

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
            if (ProjectAssetCache.Instance != null)
            {
                await ProjectAssetCache.Instance.InitializeAsync();
                CUL.Log("1/2: ProjectAssetCache готов.");
            }
            else
            {
                throw new Exception("Не удалось найти или создать ProjectAssetCache!");
            }

            await InitializeCharacterManagerAsync();

            var rls = ResourceLoadingSystem.Instance;
            if (rls != null)
            {
                CUL.Log("2/2: ResourceLoadingSystem создан.");
            }
            else
            {
                throw new Exception("Не удалось создать ResourceLoadingSystem!");
            }

            if (nextScene != null && nextScene.RuntimeKeyIsValid())
            {
                CUL.Success("Все системы готовы. Переход к игровой сцене...");
                await Addressables.LoadSceneAsync(nextScene).Task;

            }
            else
            {
                CUL.LogError("Сцена для загрузки не назначена в инспекторе (поле Next Scene)!");
            }
        }
        catch (Exception e)
        {
            CUL.LogError($"КРИТИЧЕСКАЯ ОШИБКА: {e.Message}\n{e.StackTrace}");
        }
    }

    private void OnDestroy()
    {
        CUL.Log("Объект уничтожен.");
    }

    private async Task InitializeCharacterManagerAsync()
    {
        var manager = FindObjectOfType<CharacterManager>();

        if (manager == null)
        {
            var go = new GameObject("[CharacterManager]");
            manager = go.AddComponent<CharacterManager>();
            DontDestroyOnLoad(go);
        }

        await manager.InitializeAsync();
    }
}