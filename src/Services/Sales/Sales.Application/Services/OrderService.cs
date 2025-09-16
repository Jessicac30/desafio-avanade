using AutoMapper;
using Sales.Application.DTOs;
using Sales.Domain.Entities;
using Sales.Domain.Interfaces;
using Shared.Common.Messaging;
using Shared.Common.Models;

namespace Sales.Application.Services;

public interface IOrderService
{
    Task<ApiResponse<OrderDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<OrderDto>> GetByOrderNumberAsync(string orderNumber);
    Task<ApiResponse<IEnumerable<OrderDto>>> GetByCustomerIdAsync(string customerId);
    Task<ApiResponse<IEnumerable<OrderDto>>> GetAllAsync();
    Task<ApiResponse<IEnumerable<OrderDto>>> GetByStatusAsync(OrderStatus status);
    Task<ApiResponse<OrderDto>> CreateAsync(CreateOrderDto createOrderDto);
    Task<ApiResponse<OrderDto>> UpdateAsync(Guid id, UpdateOrderDto updateOrderDto);
    Task<ApiResponse> DeleteAsync(Guid id);
    Task<ApiResponse> AddItemAsync(Guid orderId, AddOrderItemDto addItemDto);
    Task<ApiResponse> RemoveItemAsync(Guid orderId, Guid productId);
    Task<ApiResponse> UpdateItemQuantityAsync(Guid orderId, Guid productId, UpdateOrderItemDto updateItemDto);
    Task<ApiResponse> ConfirmOrderAsync(Guid id);
    Task<ApiResponse> CompleteOrderAsync(Guid id);
    Task<ApiResponse> CancelOrderAsync(Guid id);
}

public class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IMapper _mapper;
    private readonly IMessageBus _messageBus;

    public OrderService(IOrderRepository orderRepository, IMapper mapper, IMessageBus messageBus)
    {
        _orderRepository = orderRepository;
        _mapper = mapper;
        _messageBus = messageBus;
    }

    public async Task<ApiResponse<OrderDto>> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return ApiResponse<OrderDto>.ErrorResult("Pedido não encontrado");

        var orderDto = _mapper.Map<OrderDto>(order);
        return ApiResponse<OrderDto>.SuccessResult(orderDto);
    }

    public async Task<ApiResponse<OrderDto>> GetByOrderNumberAsync(string orderNumber)
    {
        var order = await _orderRepository.GetByOrderNumberAsync(orderNumber);
        if (order == null)
            return ApiResponse<OrderDto>.ErrorResult("Pedido não encontrado");

        var orderDto = _mapper.Map<OrderDto>(order);
        return ApiResponse<OrderDto>.SuccessResult(orderDto);
    }

    public async Task<ApiResponse<IEnumerable<OrderDto>>> GetByCustomerIdAsync(string customerId)
    {
        var orders = await _orderRepository.GetByCustomerIdAsync(customerId);
        var orderDtos = _mapper.Map<IEnumerable<OrderDto>>(orders);
        return ApiResponse<IEnumerable<OrderDto>>.SuccessResult(orderDtos);
    }

    public async Task<ApiResponse<IEnumerable<OrderDto>>> GetAllAsync()
    {
        var orders = await _orderRepository.GetAllAsync();
        var orderDtos = _mapper.Map<IEnumerable<OrderDto>>(orders);
        return ApiResponse<IEnumerable<OrderDto>>.SuccessResult(orderDtos);
    }

    public async Task<ApiResponse<IEnumerable<OrderDto>>> GetByStatusAsync(OrderStatus status)
    {
        var orders = await _orderRepository.GetByStatusAsync(status);
        var orderDtos = _mapper.Map<IEnumerable<OrderDto>>(orders);
        return ApiResponse<IEnumerable<OrderDto>>.SuccessResult(orderDtos);
    }

    public async Task<ApiResponse<OrderDto>> CreateAsync(CreateOrderDto createOrderDto)
    {
        var orderNumber = await GenerateOrderNumber();
        
        var order = new Order
        {
            OrderNumber = orderNumber,
            CustomerId = createOrderDto.CustomerId,
            CustomerName = createOrderDto.CustomerName,
            CustomerEmail = createOrderDto.CustomerEmail,
            OrderDate = DateTime.UtcNow
        };

        // Adicionar itens
        foreach (var itemDto in createOrderDto.Items)
        {
            order.AddItem(itemDto.ProductId, itemDto.ProductName, itemDto.UnitPrice, itemDto.Quantity);
        }

        var createdOrder = await _orderRepository.AddAsync(order);
        var orderDto = _mapper.Map<OrderDto>(createdOrder);

        // Publicar evento de pedido criado
        await _messageBus.PublishAsync(new 
        { 
            OrderId = createdOrder.Id,
            OrderNumber = createdOrder.OrderNumber,
            CustomerId = createdOrder.CustomerId,
            Items = createdOrder.Items.Select(i => new { i.ProductId, i.Quantity }),
            Action = "OrderCreated" 
        }, "sales.order.created");

        return ApiResponse<OrderDto>.SuccessResult(orderDto, "Pedido criado com sucesso");
    }

    public async Task<ApiResponse<OrderDto>> UpdateAsync(Guid id, UpdateOrderDto updateOrderDto)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return ApiResponse<OrderDto>.ErrorResult("Pedido não encontrado");

        if (order.Status != OrderStatus.Pending)
            return ApiResponse<OrderDto>.ErrorResult("Apenas pedidos pendentes podem ser editados");

        order.CustomerName = updateOrderDto.CustomerName;
        order.CustomerEmail = updateOrderDto.CustomerEmail;
        order.UpdatedAt = DateTime.UtcNow;

        var updatedOrder = await _orderRepository.UpdateAsync(order);
        var orderDto = _mapper.Map<OrderDto>(updatedOrder);

        return ApiResponse<OrderDto>.SuccessResult(orderDto, "Pedido atualizado com sucesso");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        if (!await _orderRepository.ExistsAsync(id))
            return ApiResponse.ErrorResult("Pedido não encontrado");

        await _orderRepository.DeleteAsync(id);

        // Publicar evento de pedido removido
        await _messageBus.PublishAsync(new { OrderId = id, Action = "OrderDeleted" }, "sales.order.deleted");

        return ApiResponse.SuccessResult("Pedido removido com sucesso");
    }

    public async Task<ApiResponse> AddItemAsync(Guid orderId, AddOrderItemDto addItemDto)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
            return ApiResponse.ErrorResult("Pedido não encontrado");

        if (order.Status != OrderStatus.Pending)
            return ApiResponse.ErrorResult("Apenas pedidos pendentes podem ter itens adicionados");

        try
        {
            order.AddItem(addItemDto.ProductId, addItemDto.ProductName, addItemDto.UnitPrice, addItemDto.Quantity);
            await _orderRepository.UpdateAsync(order);

            // Publicar evento de item adicionado
            await _messageBus.PublishAsync(new 
            { 
                OrderId = orderId,
                ProductId = addItemDto.ProductId,
                Quantity = addItemDto.Quantity,
                Action = "ItemAdded" 
            }, "sales.order.item.added");

            return ApiResponse.SuccessResult("Item adicionado com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }

    public async Task<ApiResponse> RemoveItemAsync(Guid orderId, Guid productId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
            return ApiResponse.ErrorResult("Pedido não encontrado");

        if (order.Status != OrderStatus.Pending)
            return ApiResponse.ErrorResult("Apenas pedidos pendentes podem ter itens removidos");

        order.RemoveItem(productId);
        await _orderRepository.UpdateAsync(order);

        // Publicar evento de item removido
        await _messageBus.PublishAsync(new 
        { 
            OrderId = orderId,
            ProductId = productId,
            Action = "ItemRemoved" 
        }, "sales.order.item.removed");

        return ApiResponse.SuccessResult("Item removido com sucesso");
    }

    public async Task<ApiResponse> UpdateItemQuantityAsync(Guid orderId, Guid productId, UpdateOrderItemDto updateItemDto)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
            return ApiResponse.ErrorResult("Pedido não encontrado");

        if (order.Status != OrderStatus.Pending)
            return ApiResponse.ErrorResult("Apenas pedidos pendentes podem ter itens atualizados");

        try
        {
            order.UpdateItemQuantity(productId, updateItemDto.Quantity);
            await _orderRepository.UpdateAsync(order);

            return ApiResponse.SuccessResult("Quantidade do item atualizada com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }

    public async Task<ApiResponse> ConfirmOrderAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return ApiResponse.ErrorResult("Pedido não encontrado");

        try
        {
            order.ConfirmOrder();
            await _orderRepository.UpdateAsync(order);

            // Publicar evento de pedido confirmado (para reservar estoque)
            await _messageBus.PublishAsync(new 
            { 
                OrderId = order.Id,
                Items = order.Items.Select(i => new { i.ProductId, i.Quantity }),
                Action = "OrderConfirmed" 
            }, "sales.order.confirmed");

            return ApiResponse.SuccessResult("Pedido confirmado com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }

    public async Task<ApiResponse> CompleteOrderAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return ApiResponse.ErrorResult("Pedido não encontrado");

        try
        {
            order.CompleteOrder();
            await _orderRepository.UpdateAsync(order);

            // Publicar evento de pedido finalizado
            await _messageBus.PublishAsync(new 
            { 
                OrderId = order.Id,
                CustomerId = order.CustomerId,
                TotalAmount = order.TotalAmount,
                Action = "OrderCompleted" 
            }, "sales.order.completed");

            return ApiResponse.SuccessResult("Pedido finalizado com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }

    public async Task<ApiResponse> CancelOrderAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return ApiResponse.ErrorResult("Pedido não encontrado");

        try
        {
            order.CancelOrder();
            await _orderRepository.UpdateAsync(order);

            // Publicar evento de pedido cancelado (para liberar estoque se necessário)
            await _messageBus.PublishAsync(new 
            { 
                OrderId = order.Id,
                Items = order.Items.Select(i => new { i.ProductId, i.Quantity }),
                Action = "OrderCancelled" 
            }, "sales.order.cancelled");

            return ApiResponse.SuccessResult("Pedido cancelado com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }

    private async Task<string> GenerateOrderNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var random = new Random().Next(1000, 9999);
        return $"ORD-{timestamp}-{random}";
    }
}
