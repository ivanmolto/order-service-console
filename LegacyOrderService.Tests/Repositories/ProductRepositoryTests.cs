using Xunit;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using LegacyOrderService.Configuration;
using LegacyOrderService.Data;

namespace LegacyOrderService.Tests.Repositories;

public class ProductRepositoryTests
{
    private readonly ProductRepository _sut; // System Under Test

    public ProductRepositoryTests()
    {
        var settings = new ProductCatalogSettings
        {
            Products = new Dictionary<string, decimal>
            {
                ["Widget"] = 12.99m,
                ["Gadget"] = 15.49m,
                ["Doohickey"] = 8.75m
            }
        };

        _sut = new ProductRepository(
            Options.Create(settings),
            NullLogger<ProductRepository>.Instance
        );
    }

    [Fact]
    public async Task GetPriceAsync_ValidProduct_ReturnsCorrectPrice()
    {
        // Act
        var price = await _sut.GetPriceAsync("Widget");

        // Assert
        price.Should().Be(12.99m);
    }

    [Theory]
    [InlineData("widget")]
    [InlineData("WIDGET")]
    [InlineData("WiDgEt")]
    public async Task GetPriceAsync_CaseInsensitive_ReturnsCorrectPrice(string productName)
    {
        // Act
        var price = await _sut.GetPriceAsync(productName);

        // Assert
        price.Should().Be(12.99m);
    }

    [Fact]
    public async Task GetPriceAsync_UnknownProduct_ThrowsKeyNotFoundException()
    {
        // Act
        Func<Task> act = async () => await _sut.GetPriceAsync("NonExistentProduct");

        // Assert
        await act.Should()
            .ThrowAsync<KeyNotFoundException>()
            .WithMessage("*NonExistentProduct*not found*");
    }

    [Fact]
    public async Task GetPriceAsync_UnknownProduct_ExceptionIncludesAvailableProducts()
    {
        // Act
        Func<Task> act = async () => await _sut.GetPriceAsync("InvalidProduct");

        // Assert
        var exception = await act.Should()
            .ThrowAsync<KeyNotFoundException>();

        exception.Which.Message.Should().Contain("Widget");
        exception.Which.Message.Should().Contain("Gadget");
        exception.Which.Message.Should().Contain("Doohickey");
    }
}
