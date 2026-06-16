namespace ConcurrencyShowcase.API.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; } // 庫存數量
}