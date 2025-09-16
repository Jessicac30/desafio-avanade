using AutoMapper;
using FluentAssertions;
using Inventory.Application.DTOs;
using Inventory.Application.Services;
using Inventory.Domain.Entities;
using Inventory.Domain.Interfaces;
using Moq;
using Shared.Common.Messaging;
using Xunit;

namespace Inventory.Tests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _mockRepository;
    private readonly Mock<IMapper> _mockMapper;
    private readonly Mock<IMessageBus> _mockMessageBus;
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _mockRepository = new Mock<IProductRepository>();
        _mockMapper = new Mock<IMapper>();
        _mockMessageBus = new Mock<IMessageBus>();
        _service = new ProductService(_mockRepository.Object, _mockMapper.Object, _mockMessageBus.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductExists_ShouldReturnSuccessResult()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test Product" };
        var productDto = new ProductDto { Id = productId, Name = "Test Product" };

        _mockRepository.Setup(r => r.GetByIdAsync(productId))
            .ReturnsAsync(product);
        _mockMapper.Setup(m => m.Map<ProductDto>(product))
            .Returns(productDto);

        // Act
        var result = await _service.GetByIdAsync(productId);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Should().BeEquivalentTo(productDto);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductDoesNotExist_ShouldReturnErrorResult()
    {
        // Arrange
        var productId = Guid.NewGuid();
        _mockRepository.Setup(r => r.GetByIdAsync(productId))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _service.GetByIdAsync(productId);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Produto não encontrado");
    }

    [Fact]
    public async Task CreateAsync_WhenSkuAlreadyExists_ShouldReturnErrorResult()
    {
        // Arrange
        var createDto = new CreateProductDto { Sku = "EXISTING-SKU" };
        _mockRepository.Setup(r => r.SkuExistsAsync(createDto.Sku, null))
            .ReturnsAsync(true);

        // Act
        var result = await _service.CreateAsync(createDto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("SKU já existe");
    }

    [Fact]
    public async Task ReserveStockAsync_WhenInsufficientStock_ShouldReturnErrorResult()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Quantity = 5 };
        var reserveQuantity = 10;

        _mockRepository.Setup(r => r.GetByIdAsync(productId))
            .ReturnsAsync(product);

        // Act
        var result = await _service.ReserveStockAsync(productId, reserveQuantity);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Estoque insuficiente");
    }
}
