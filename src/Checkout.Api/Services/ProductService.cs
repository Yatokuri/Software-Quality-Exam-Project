using Checkout.Api.Models;

namespace Checkout.Api.Services;

public class ProductService
{
    private readonly List<Product> _products = new()
    {
        new Product
        {
            Id = 1001,
            Name = "Wireless Headphones",
            Price = 499.00m
        },
        new Product
        {
            Id = 1002,
            Name = "Mechanical Keyboard",
            Price = 799.00m
        },
        new Product
        {
            Id = 1003,
            Name = "Wireless Mouse",
            Price = 299.00m
        }
    };

    public IReadOnlyList<Product> GetAll()
    {
        return _products.AsReadOnly();
    }

    public Product? GetById(int id)
    {
        return _products.FirstOrDefault(p => p.Id == id);
    }
}