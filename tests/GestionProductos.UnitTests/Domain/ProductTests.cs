using GestionProductos.Domain.Entities;
using GestionProductos.Domain.Exceptions;

namespace GestionProductos.UnitTests.Domain;

public class ProductTests
{
    [Fact]
    public void Create_WithValidData_ReturnsActiveProduct()
    {
        var product = Product.Create("Mouse", "Inalámbrico", 50m, 10);

        Assert.Equal("Mouse", product.Name);
        Assert.True(product.IsActive);
    }

    [Fact]
    public void Create_WithEmptyName_Throws()
    {
        Assert.Throws<DomainException>(() => Product.Create("  ", null, 10m, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_WithInvalidPrice_Throws(decimal price)
    {
        Assert.Throws<DomainException>(() => Product.Create("Mouse", null, price, 1));
    }

    [Fact]
    public void Create_WithNegativeStock_Throws()
    {
        Assert.Throws<DomainException>(() => Product.Create("Mouse", null, 10m, -1));
    }
}