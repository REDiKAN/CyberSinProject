using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Systems.ResourceLoading.Core
{
    /// <summary>
    /// Универсальный интерфейс для асинхронной загрузки ресурсов.
    /// Абстрагирует логику загрузки от конкретных реализаций (Addressables, Resources и т.д.)
    /// </summary>
    public interface IResourceLoader
    {
        /// <summary>
        /// Асинхронно загружает ресурс по адресу.
        /// </summary>
        /// <typeparam name="T">Тип ресурса (Sprite, Texture2D, DialogueContainer и т.д.)</typeparam>
        /// <param name="address">Адрес ресурса (путь или GUID)</param>
        /// <returns>Загруженный ресурс или null при ошибке</returns>
        Task<T> LoadAsync<T>(string address) where T : UnityEngine.Object;

        /// <summary>
        /// Асинхронно загружает ресурс по GUID.
        /// </summary>
        Task<T> LoadByGuidAsync<T>(string guid) where T : UnityEngine.Object;

        /// <summary>
        /// Проверяет, инициализирован ли загрузчик.
        /// </summary>
        bool IsInitialized { get; }

        /// <summary>
        /// Ожидает завершения инициализации.
        /// </summary>
        Task WaitUntilInitialized();

        /// <summary>
        /// Выгружает ресурс из памяти.
        /// </summary>
        void Unload<T>(T asset) where T : UnityEngine.Object;

        /// <summary>
        /// Выгружает все ресурсы указанного типа.
        /// </summary>
        void UnloadAll<T>() where T : UnityEngine.Object;
    }
}
