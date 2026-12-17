using StroyShopik.Models;

namespace StroyShopik.Services;

/// <summary>Текущий пользователь (null — гость).</summary>
public static class Session
{
    /// <summary>
    /// Авторизованный пользователь; null — гость.
    /// </summary>
    public static UserAccount CurrentUser { get; set; }

    /// <summary>
    /// ФИО для отображения в окне: пользователь или «Гость».
    /// </summary>
    public static string DisplayName => CurrentUser?.FullName ?? AppConfig.GuestName;
    /// <summary>
    /// Вошёл ли администратор.
    /// </summary>
    public static bool IsAdministrator => CurrentUser?.RoleName == AppConfig.RoleAdministrator;
    /// <summary>
    /// Вошёл ли менеджер.
    /// </summary>
    public static bool IsManager => CurrentUser?.RoleName == AppConfig.RoleManager;
}
