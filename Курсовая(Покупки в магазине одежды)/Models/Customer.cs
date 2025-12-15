using System;

namespace Курсовая_Покупки_в_магазине_одежды_.Models
{
    public class Customer
    {
        public int CustomerId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public DateTime RegistrationDate { get; set; }

        // Обычное свойство, а не вычисляемое
        public string Username { get; set; }

        // Для обратной совместимости
        public int Id
        {
            get => CustomerId;
            set => CustomerId = value;
        }

        public DateTime CreatedDate
        {
            get => RegistrationDate;
            set => RegistrationDate = value;
        }

        public int OrdersCount { get; set; }
        public decimal TotalSpent { get; set; }
    }
}