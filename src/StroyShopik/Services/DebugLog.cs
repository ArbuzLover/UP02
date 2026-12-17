using System.Diagnostics;

namespace StroyShopik.Services;

/// <summary>
/// Отладочный вывод. Использует классы System.Diagnostics: Debug (работает только в Debug-сборке,
/// выводится в окно «Вывод» Visual Studio), Trace (работает и в Release), Stopwatch (замер времени).
/// </summary>
public static class DebugLog
{
    /// <summary>
    /// Выводит информационное сообщение в окно отладки (только в Debug-сборке).
    /// </summary>
    /// <param name="message">Текст сообщения.</param>
    public static void Info(string message)
    {
        Debug.WriteLine($"[INFO ] {DateTime.Now:HH:mm:ss.fff} {message}");
    }

    /// <summary>
    /// Записывает ошибку в окно отладки и в трассировку (Debug и Trace).
    /// </summary>
    /// <param name="context">Описание места возникновения ошибки.</param>
    /// <param name="exception">Возникшее исключение.</param>
    public static void Error(string context, Exception exception)
    {
        string text = $"[ERROR] {DateTime.Now:HH:mm:ss.fff} {context}: {exception.GetType().Name} — {exception.Message}";
        Debug.WriteLine(text);
        Trace.TraceError(text);
    }

    /// <summary>
    /// Запускает секундомер для замера длительности операции.
    /// </summary>
    /// <returns>Запущенный секундомер.</returns>
    public static Stopwatch StartTimer()
    {
        return Stopwatch.StartNew();
    }

    /// <summary>
    /// Останавливает секундомер и выводит длительность операции.
    /// </summary>
    /// <param name="stopwatch">Секундомер, запущенный методом StartTimer.</param>
    /// <param name="operation">Название измеряемой операции.</param>
    public static void StopTimer(Stopwatch stopwatch, string operation)
    {
        stopwatch.Stop();
        Info($"{operation} за {stopwatch.ElapsedMilliseconds} мс");
    }
}
