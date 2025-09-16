using Shared.Common.Models;

namespace Inventory.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; }
    public int MinimumStock { get; set; }
    public string Category { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public bool IsLowStock() => Quantity <= MinimumStock;
    public bool IsOutOfStock() => Quantity <= 0;

    public void UpdateQuantity(int newQuantity)
    {
        if (newQuantity < 0)
            throw new ArgumentException("Quantidade não pode ser negativa");
        
        Quantity = newQuantity;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ReserveStock(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantidade deve ser maior que zero");
        
        if (quantity > Quantity)
            throw new InvalidOperationException("Estoque insuficiente");

        Quantity -= quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ReleaseStock(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantidade deve ser maior que zero");

        Quantity += quantity;
        UpdatedAt = DateTime.UtcNow;
    }
}
