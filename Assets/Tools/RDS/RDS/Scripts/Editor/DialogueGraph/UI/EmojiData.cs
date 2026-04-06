using System.Collections.Generic;

namespace DialogueSystem.Editor.UI
{
    /// <summary>
    /// Категории эмодзи в соответствии с Unicode-стандартом.
    /// </summary>
    public enum EmojiCategory
    {
        Smileys, People, Animals, Food, Activities, Objects, Symbols, Flags
    }

    /// <summary>
    /// DTO для хранения данных эмодзи. Не маркирован как Serializable,
    /// так как данные загружаются статически в редакторе.
    /// </summary>
    public class EmojiData
    {
        public string Symbol { get; set; }
        public string Name { get; set; }
        public List<string> Keywords { get; set; }
        public EmojiCategory Category { get; set; }
    }

    /// <summary>
    /// Статический репозиторий эмодзи. Легко расширяется или заменяется на загрузку из JSON.
    /// </summary>
    public static class EmojiDatabase
    {
        public static readonly IReadOnlyList<EmojiData> AllEmojis = new List<EmojiData>
        {
            // Smileys
            new EmojiData { Symbol = "😀", Name = "grinning", Keywords = new List<string> { "smile", "happy", "joy" }, Category = EmojiCategory.Smileys },
            new EmojiData { Symbol = "😊", Name = "blushing", Keywords = new List<string> { "shy", "pleased", "warm" }, Category = EmojiCategory.Smileys },
            new EmojiData { Symbol = "😂", Name = "joy", Keywords = new List<string> { "laugh", "cry", "lol" }, Category = EmojiCategory.Smileys },
            // People
            new EmojiData { Symbol = "👍", Name = "thumbs_up", Keywords = new List<string> { "like", "approve", "good" }, Category = EmojiCategory.People },
            new EmojiData { Symbol = "👋", Name = "waving", Keywords = new List<string> { "hello", "goodbye", "wave" }, Category = EmojiCategory.People },
            // Animals
            new EmojiData { Symbol = "🐶", Name = "dog", Keywords = new List<string> { "pet", "animal", "bark" }, Category = EmojiCategory.Animals },
            new EmojiData { Symbol = "🐱", Name = "cat", Keywords = new List<string> { "pet", "animal", "meow" }, Category = EmojiCategory.Animals },
            // Food
            new EmojiData { Symbol = "🍕", Name = "pizza", Keywords = new List<string> { "food", "cheese", "fast" }, Category = EmojiCategory.Food },
            new EmojiData { Symbol = "☕", Name = "coffee", Keywords = new List<string> { "drink", "hot", "caffeine" }, Category = EmojiCategory.Food },
            // Add more emojis here or load from JSON/ScriptableObject
        }.AsReadOnly();
    }
}