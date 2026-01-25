using System;
using System.Collections.Generic;

/// <summary>
/// Управляет выполнением команд отмены/повтора в графе диалога
/// </summary>
public class UndoManager
{
    private readonly DialogueGraphView graphView;
    private readonly Stack<ICommand> undoStack = new Stack<ICommand>();
    private bool isUndoing = false;

    // Максимальное количество команд в стеке отмены
    private const int MAX_UNDO_STACK_SIZE = 100;
    private const int MEMORY_CLEANUP_THRESHOLD = 50; // Порог для очистки памяти

    public UndoManager(DialogueGraphView graphView)
    {
        this.graphView = graphView;
    }

    /// <summary>
    /// Выполняет команду и добавляет её в стек отмены
    /// </summary>
    public void ExecuteCommand(ICommand command)
    {
        if (isUndoing)
            return;

        // Выполняем команду
        command.Execute();

        // Добавляем в стек отмены
        undoStack.Push(command);

        // Проверяем и ограничиваем размер стека
        TrimUndoStack();

        // Отмечаем изменения в графе
        graphView.MarkUnsavedChangeWithoutFile();
    }

    /// <summary>
    /// Отменяет последнюю выполненную команду
    /// </summary>
    public void Undo()
    {
        if (undoStack.Count == 0)
            return;

        isUndoing = true;

        // Извлекаем команду из стека
        ICommand command = undoStack.Pop();

        // Выполняем отмену
        command.Undo();

        // Отмечаем изменения в графе
        graphView.MarkUnsavedChangeWithoutFile();

        isUndoing = false;
    }

    /// <summary>
    /// Очищает стеки отмены/повтора
    /// </summary>
    public void ClearStacks()
    {
        undoStack.Clear();
        System.GC.Collect(); // Явная очистка памяти
    }

    /// <summary>
    /// Проверяет, есть ли команды для отмены
    /// </summary>
    public bool CanUndo()
    {
        return undoStack.Count > 0;
    }

    /// <summary>
    /// Ограничивает размер стека отмены до максимального значения
    /// </summary>
    private void TrimUndoStack()
    {
        if (undoStack.Count <= MAX_UNDO_STACK_SIZE)
            return;

        // Если превышен порог для очистки памяти, выполняем принудительную сборку
        if (undoStack.Count > MEMORY_CLEANUP_THRESHOLD)
        {
            System.GC.Collect();
        }

        // Удаляем самые старые команды, оставляя последние MAX_UNDO_STACK_SIZE
        while (undoStack.Count > MAX_UNDO_STACK_SIZE)
        {
            ICommand oldestCommand = undoStack.Pop();

            // Если команда поддерживает освобождение ресурсов, вызываем этот метод
            if (oldestCommand is IDisposable disposableCommand)
            {
                disposableCommand.Dispose();
            }

            // Явное удаление ссылок для сборщика мусора
            oldestCommand = null;
        }

        // Принудительная сборка мусора при превышении порога
        if (undoStack.Count > MEMORY_CLEANUP_THRESHOLD)
        {
            System.GC.Collect();
        }
    }
}