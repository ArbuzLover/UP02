using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using StroyShopik.Services;

namespace StroyShopik;

/// <summary>Точка входа приложения «ООО «СтройМатериалы»».</summary>
public partial class App : Application
{
    /// <summary>
    /// Создаёт экземпляр класса App.
    /// </summary>
    static App()
    {
        // Русская культура для дат, чисел и календаря во всех окнах
        var culture = new CultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }

    /// <summary>
    /// Создаёт экземпляр класса App.
    /// </summary>
    public App()
    {
        // Любое необработанное исключение не должно приводить к аварийному завершению
        DispatcherUnhandledException += OnDispatcherUnhandledException;
    }

    /// <summary>
    /// Обрабатывает необработанное исключение: записывает его в журнал и показывает сообщение, не завершая приложение.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        DebugLog.Error("Необработанное исключение", e.Exception);
        Dialogs.Error("В приложении произошла непредвиденная ошибка. Повторите действие; "
            + "если ошибка повторяется, обратитесь к администратору.\n\nПодробности: " + e.Exception.Message);
        e.Handled = true;
    }
}
