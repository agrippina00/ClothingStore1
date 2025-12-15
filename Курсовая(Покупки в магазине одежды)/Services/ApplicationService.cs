using Курсовая_Покупки_в_магазине_одежды_.Models;
using System;
using System.Collections.Generic;

namespace Курсовая_Покупки_в_магазине_одежды_.Services
{
    public static class ApplicationService
    {
        private static User _currentUser;

        // Событие для уведомления об изменении пользователя
        public static event EventHandler UserChanged;

        public static User CurrentUser
        {
            get => _currentUser;
            set
            {
                _currentUser = value;
                // Вызываем событие при изменении пользователя
                UserChanged?.Invoke(null, EventArgs.Empty);
            }
        }

        public static string ConnectionString { get; } =
            "Data Source=.\\SQLEXPRESS;Initial Catalog=ClothingStoreDB;Integrated Security=True;";

        // Проверка прав доступа
        public static bool HasAccess(string requiredRole)
        {
            if (CurrentUser == null) return false;

            // Администратор имеет доступ ко всему
            if (CurrentUser.Role == "Admin") return true;

            // Продавцы имеют доступ к продажам и товарам
            if (CurrentUser.Role == "Seller" &&
                (requiredRole == "Seller" || requiredRole == "Client" || requiredRole == "Guest"))
                return true;

            // Клиенты имеют доступ только к покупкам
            if (CurrentUser.Role == "Client" &&
                (requiredRole == "Client" || requiredRole == "Guest"))
                return true;

            // Гости имеют минимальные права
            if (CurrentUser.Role == "Guest" && requiredRole == "Guest")
                return true;

            return false;
        }

        // Проверка является ли пользователь администратором
        public static bool IsAdmin => CurrentUser?.Role == "Admin";

        // Проверка является ли пользователь продавцом
        public static bool IsSeller => CurrentUser?.Role == "Seller";

        // Проверка является ли пользователь клиентом
        public static bool IsClient => CurrentUser?.Role == "Client";

        // Проверка является ли пользователь гостем
        public static bool IsGuest => CurrentUser?.Role == "Guest";

        public static void Logout()
        {
            _currentUser = null;
            // Вызываем событие при выходе
            UserChanged?.Invoke(null, EventArgs.Empty);
        }

        // Метод для получения ID текущего пользователя
        public static int? GetCurrentUserId()
        {
            return CurrentUser?.Id;
        }

        // Метод для получения имени текущего пользователя
        public static string GetCurrentUserName()
        {
            if (CurrentUser == null)
                return "Гость";

            // Используем FullName, если оно есть, иначе Username
            if (!string.IsNullOrEmpty(CurrentUser.FullName))
                return CurrentUser.FullName;

            return CurrentUser.Username ?? "Пользователь";
        }

        // Метод для проверки авторизации
        public static bool IsAuthenticated => CurrentUser != null;

        // Метод для получения email текущего пользователя
        public static string GetCurrentUserEmail()
        {
            return CurrentUser?.Email ?? string.Empty;
        }

        // Метод для получения роли текущего пользователя
        public static string GetCurrentUserRole()
        {
            return CurrentUser?.Role ?? "Guest";
        }

        // Метод для получения телефона текущего пользователя


        // Метод для получения адреса текущего пользователя


        // Метод для проверки активности пользователя
        public static bool IsCurrentUserActive => CurrentUser?.IsActive ?? false;

        // Метод для получения полной информации о пользователе
        public static string GetCurrentUserInfo()
        {
            if (CurrentUser == null)
                return "Гость";

            var info = CurrentUser.FullName ?? CurrentUser.Username;
            if (!string.IsNullOrEmpty(CurrentUser.Email))
                info += $" ({CurrentUser.Email})";

            return info;
        }

        // === ДОБАВЛЕННЫЕ СВОЙСТВА ДЛЯ ПЕРЕНОСА КОРЗИНЫ ===
        // Данные для переноса корзины гостя (ОСТАВЬТЕ ТОЛЬКО ОДИН ЭКЗЕМПЛЯР!)
        public static List<GuestCartItem> GuestCartTransferData { get; set; }

        // Класс для данных корзины гостя
        public class GuestCartItem
        {
            public int ProductId { get; set; }
            public string Name { get; set; }
            public string Details { get; set; }
            public string Icon { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
        }
    }
}