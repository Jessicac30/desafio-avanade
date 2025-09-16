using AutoMapper;
using FluentAssertions;
using Moq;
using Sales.Application.DTOs;
using Sales.Application.Services;
using Sales.Domain.Entities;
using Sales.Domain.Interfaces;
using Shared.Common.Messaging;
using Xunit;

namespace Sales.Tests;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _mockRepository;
    private readonly Mock<IMapper> _mockMapper;
    private readonly Mock<IMessageBus> _mockMessageBus;
    private readonly OrderService _service;

    public OrderServiceTests()
    {
        _mockRepository = new Mock<IOrderRepository>();
        _mockMapper = new Mock<IMapper>();
        _mockMessageBus = new Mock<IMessageBus>();
        _service = new OrderService(_mockRepository.Object, _mockMapper.Object, _mockMessageBus.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WhenOrderExists_ShouldReturnSuccessResult()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = new Order { Id = orderId, OrderNumber = "ORD-001" };
        var orderDto = new OrderDto { Id = orderId, OrderNumber = "ORD-001" };

        _mockRepository.Setup(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order);
        _mockMapper.Setup(m => m.Map<OrderDto>(order))
            .Returns(orderDto);

        // Act
        var result = await _service.GetByIdAsync(orderId);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Should().BeEquivalentTo(orderDto);
    }

    [Fact]
    public async Task GetByIdAsync_WhenOrderDoesNotExist_ShouldReturnErrorResult()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        _mockRepository.Setup(r => r.GetByIdAsync(orderId))
            .ReturnsAsync((Order?)null);

        // Act
        var result = await _service.GetByIdAsync(orderId);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Pedido não encontrado");
    }

    [Fact]
    public async Task ConfirmOrderAsync_WhenOrderIsPending_ShouldReturnSuccessResult()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = new Order 
        { 
            Id = orderId, 
            Status = OrderStatus.Pending,
            Items = new List<OrderItem> { new() { ProductId = Guid.NewGuid(), Quantity = 1 } }
        };

        _mockRepository.Setup(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order);
        _mockRepository.Setup(r => r.UpdateAsync(It.IsAny<Order>()))
            .ReturnsAsync(order);

        // Act
        var result = await _service.ConfirmOrderAsync(orderId);

        // Assert
        result.Success.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public async Task ConfirmOrderAsync_WhenOrderIsNotPending_ShouldReturnErrorResult()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = new Order 
        { 
            Id = orderId, 
            Status = OrderStatus.Completed
        };

        _mockRepository.Setup(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order);

        // Act
        var result = await _service.ConfirmOrderAsync(orderId);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Pedido não pode ser confirmado no status atual");
    }
}
