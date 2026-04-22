using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    private static CharacterManager _instance;
    public static CharacterManager Instance => _instance;

    private Dictionary<string, CharacterData> characterCache = new Dictionary<string, CharacterData>();
    private bool _isLoaded = false;

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        if (Application.isPlaying) DontDestroyOnLoad(gameObject);

        // Запускаем инициализацию, но не ждём синхронно в Awake
        StartCoroutine(InitializeAndLoadCharactersAsync());
    }

    private IEnumerator InitializeAndLoadCharactersAsync()
    {
        var cache = ProjectAssetCache.Instance;
        if (cache == null)
        {
            Debug.LogError("[CharacterManager] ProjectAssetCache.Instance равен null! Проверьте наличие скрипта в сцене или настройки Addressables.");
            yield break;
        }

        // Ждём полной инициализации Addressables и загрузки карты GUID
        yield return cache.WaitUntilInitialized();

        // Только теперь безопасно запрашиваем ассеты
        var characters = cache.GetAssetsOfType<CharacterData>();
        
        characterCache.Clear();
        foreach (var character in characters)
        {
            if (character != null && !string.IsNullOrEmpty(character.name))
            {
                characterCache[character.name] = character;
            }
        }
        
        _isLoaded = true;
        Debug.Log($"[CharacterManager] Загружено {characterCache.Count} персонажей.");
    }

    private IEnumerator LoadAllCharactersCoroutine()
    {
        // Ждем, пока ProjectAssetCache полностью инициализируется (загрузит Addressables)
        yield return ProjectAssetCache.Instance.WaitUntilInitialized();

        // Получаем все ассеты типа CharacterData из кэша
        var characters = ProjectAssetCache.Instance.GetAssetsOfType<CharacterData>();
        
        characterCache.Clear();
        foreach (var character in characters)
        {
            if (character != null && !string.IsNullOrEmpty(character.name))
            {
                characterCache[character.name] = character;
            }
        }
        
        _isLoaded = true;
        Debug.Log($"[CharacterManager] Загружено {characterCache.Count} персонажей.");
    }

    public CharacterData GetCharacter(string characterName)
    {
        if (string.IsNullOrEmpty(characterName))
            return null;

        if (characterCache.TryGetValue(characterName, out var character))
            return character;

        // Если кэш еще не загружен, можно попробовать подождать или вернуть null
        if (!_isLoaded)
        {
            Debug.LogWarning($"[CharacterManager] Кэш персонажей еще не загружен. Попытка получить '{characterName}'.");
        }
        else
        {
            Debug.LogWarning($"[CharacterManager] Персонаж '{characterName}' не найден в кэше.");
        }
        
        return null;
    }

    public List<CharacterData> GetAllCharacters()
    {
        return characterCache.Values.ToList();
    }
    
    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}