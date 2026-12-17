using System.Windows;

namespace StroyShopik.Services;

/// <summary>Окна сообщений с соответствующими заголовками и пиктограммами.</summary>
public static class Dialogs
{
    /// <summary>
    /// Показывает информационное сообщение.
    /// </summary>
    /// <param name="message">Текст сообщения.</param>
    /// <param name="title">Заголовок окна.</param>
    public static void Info(string message, string title = "Информация")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    /// <summary>
    /// Показывает предупреждение.
    /// </summary>
    /// <param name="message">Текст сообщения.</param>
    /// <param name="title">Заголовок окна сообщения.</param>
    public static void Warning(string message, string title = "Предупреждение")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    /// <summary>
    /// Показывает сообщение об ошибке.
    /// </summary>
    /// <param name="message">Текст сообщения.</param>
    /// <param name="title">Заголовок окна сообщения.</param>
    public static void Error(string message, string title = "Ошибка")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    /// <summary>
    /// Запрос подтверждения неотвратимой операции; по умолчанию выбран ответ «Нет».
    /// </summary>
    /// <param name="message">Текст сообщения.</param>
    /// <param name="title">Заголовок окна сообщения.</param>
    /// <returns>true, если пользователь выбрал «Да».</returns>
    public static bool Confirm(string message, string title = "Подтверждение действия")
    {
        var answer = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        return answer == MessageBoxResult.Yes;
    }

    /// <summary>
    /// Показывает сообщение об ошибке работы с БД и записывает её в журнал.
    /// </summary>
    /// <param name="exception">Возникшее исключение.</param>
    public static void DatabaseError(Exception exception)
    {
        DebugLog.Error("Ошибка БД", exception);
        Error("Не удалось выполнить операцию с базой данных. Проверьте, что SQL Server запущен, "
            + "а строка подключения в файле AppConfig.cs указана верно, и повторите действие.\n\nПодробности: "
            + exception.Message, "Ошибка базы данных");
    }
}
