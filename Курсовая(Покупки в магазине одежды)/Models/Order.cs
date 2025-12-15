using System;
using Курсовая_Покупки_в_магазине_одежды_.Models;
public class Order
{
    public int OrderId { get; set; }
    public int? CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }

    // Добавьте недостающие свойства
    public string Status { get; set; }
    public string PaymentMethod { get; set; }
    public string PaymentStatus { get; set; }
    public string CustomerName { get; set; }
}