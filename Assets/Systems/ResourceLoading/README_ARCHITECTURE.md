# Архитектура системы загрузки ресурсов

## Обзор
Новая архитектура разделяет ответственность между загрузкой ресурсов, предоставлением данных и отображением UI.

## Структура компонентов

### 1. Ядро загрузки (`Core/`)
- **IResourceLoader** - универсальный интерфейс для асинхронной загрузки
- **ProjectResourceLoader** - реализация на основе ProjectAssetCache/Addressables

### 2. Провайдеры данных (`Providers/`)
- **INovelAssetProvider** / **NovelAssetProvider** - загрузка ассетов для новелл-режима
- **IChatAssetProvider** / **ChatAssetProvider** - загрузка ассетов для чат-режима

### 3. Модели данных (`Models/`)
- **NovelScreenState** - состояние экрана новеллы (фон, персонажи, текст)
- **ChatScreenState** - состояние экрана чата (сообщения, опции)
- **CharacterVisualData**, **BackgroundVisualData**, **ChatMessageData** - модели элементов

### 4. Менеджеры (`Managers/`)
- **SceneManager** - управление памятью, предзагрузка, выгрузка ресурсов

### 5. Система целиком (`ResourceLoadingSystem.cs`)
- Единая точка входа
- Инициализирует все компоненты
- Предоставляет доступ к провайдерам и менеджерам

### 6. UI загрузочного экрана (`UI/LoadingScreenController.cs`)
- Отображает прогресс загрузки
- Гарантирует минимальное время показа
- Работает с SceneManager для загрузки сцены

## Принцип работы

```
DialogueManager (данные диалога)
       ↓
ResourceLoadingSystem (координация)
       ↓
┌──────────────┬──────────────┐
│ NovelProvider│ ChatProvider │ (загрузка конкретных ассетов)
└──────────────┴──────────────┘
       ↓
ProjectResourceLoader → ProjectAssetCache → Addressables
       ↓
SceneManager (управление памятью)
       ↓
UI Controllers (отображение)
```

## Преимущества новой архитектуры

1. **Разделение ответственности**: UI контроллеры больше не знают о путях к файлам
2. **Тестируемость**: интерфейсы позволяют мокать загрузку в тестах
3. **Асинхронность**: Task-based API для современной работы с потоками
4. **Управление памятью**: SceneManager следит за лимитами памяти
5. **Расширяемость**: легко добавить новые типы ресурсов или провайдеров

## План рефакторинга существующих контроллеров

### Этап 1: Интеграция ResourceLoadingSystem
- Добавить зависимость от ResourceLoadingSystem в DialogueManager
- Убрать прямые вызовы ProjectAssetCache из DialogueManager

### Этап 2: Рефакторинг NovellUiController
- Удалить методы загрузки ресурсов (LoadSpriteByGuid и т.д.)
- Использовать INovelAssetProvider через ResourceLoadingSystem
- Переписать на работу с NovelScreenState

### Этап 3: Рефакторинг ChatUIController
- Удалить LoadAvatar и подобные методы
- Использовать IChatAssetProvider
- Переписать на работу с ChatMessageData

### Этап 4: Интеграция LoadingScreen
- Создать префаб загрузочного экрана
- Настроить переходы через UIManager + LoadingScreen
- Протестировать на демо-сценах

## Использование

```csharp
// В любом месте кода:
await ResourceLoadingSystem.Instance.WaitUntilReady();

// Загрузка фона для новеллы:
var background = await ResourceLoadingSystem.Instance.NovelProvider
    .GetBackgroundAsync("Room1");

// Загрузка аватара для чата:
var avatar = await ResourceLoadingSystem.Instance.ChatProvider
    .GetAvatarAsync("Alise", "01");

// Предзагрузка сцены:
await ResourceLoadingSystem.Instance.SceneMgr
    .PreloadSceneAsync(assetList);
```
