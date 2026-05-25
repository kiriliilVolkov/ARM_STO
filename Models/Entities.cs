using System.ComponentModel.DataAnnotations;

namespace CarServiceARM.Models;

public class User
{
    [Key] public int Id { get; set; }
    public required string Login { get; set; }
    public required string Password { get; set; }
    public required string Role { get; set; }
}

public class Client
{
    [Key] public int Id { get; set; }
    public required string FullName { get; set; }
    public required string Phone { get; set; }
    public string? CarInfo { get; set; }
    public List<Order> Orders { get; set; } = [];
}

public class SparePart
{
    [Key] public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class Order
{
    [Key] public int Id { get; set; }
    public DateTime DateCreated { get; set; } = DateTime.UtcNow;
    public required string Description { get; set; }
    public decimal ServicePrice { get; set; }
    public decimal TotalPrice { get; set; }
    public required string Status { get; set; } = "Принят";
    public DateTime? DateCompleted { get; set; } // Nullable, так как у новых заказов даты выполнения еще нет

    public int ClientId { get; set; }
    public Client? Client { get; set; }
    public List<OrderPart> OrderParts { get; set; } = [];
}

public class OrderPart
{
    [Key] public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int SparePartId { get; set; }
    public SparePart? SparePart { get; set; }
    public int QuantityUsed { get; set; }
}