using AutoMapper;
using Inventory.Application.DTOs;
using Inventory.Domain.Entities;
using Inventory.Domain.Interfaces;
using Shared.Common.Messaging;
using Shared.Common.Models;

namespace Inventory.Application.Services;

public interface IProductService
{
    Task<ApiResponse<ProductDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<ProductDto>> GetBySkuAsync(string sku);
    Task<ApiResponse<IEnumerable<ProductDto>>> GetAllAsync();
    Task<ApiResponse<IEnumerable<ProductDto>>> GetLowStockProductsAsync();
    Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto createProductDto);
    Task<ApiResponse<ProductDto>> UpdateAsync(Guid id, UpdateProductDto updateProductDto);
    Task<ApiResponse> UpdateStockAsync(Guid id, UpdateStockDto updateStockDto);
    Task<ApiResponse> DeleteAsync(Guid id);
    Task<ApiResponse> ReserveStockAsync(Guid productId, int quantity);
    Task<ApiResponse> ReleaseStockAsync(Guid productId, int quantity);
}

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IMapper _mapper;
    private readonly IMessageBus _messageBus;

    public ProductService(IProductRepository productRepository, IMapper mapper, IMessageBus messageBus)
    {
        _productRepository = productRepository;
        _mapper = mapper;
        _messageBus = messageBus;
    }

    public async Task<ApiResponse<ProductDto>> GetByIdAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
            return ApiResponse<ProductDto>.ErrorResult("Produto não encontrado");

        var productDto = _mapper.Map<ProductDto>(product);
        return ApiResponse<ProductDto>.SuccessResult(productDto);
    }

    public async Task<ApiResponse<ProductDto>> GetBySkuAsync(string sku)
    {
        var product = await _productRepository.GetBySkuAsync(sku);
        if (product == null)
            return ApiResponse<ProductDto>.ErrorResult("Produto não encontrado");

        var productDto = _mapper.Map<ProductDto>(product);
        return ApiResponse<ProductDto>.SuccessResult(productDto);
    }

    public async Task<ApiResponse<IEnumerable<ProductDto>>> GetAllAsync()
    {
        var products = await _productRepository.GetAllAsync();
        var productDtos = _mapper.Map<IEnumerable<ProductDto>>(products);
        return ApiResponse<IEnumerable<ProductDto>>.SuccessResult(productDtos);
    }

    public async Task<ApiResponse<IEnumerable<ProductDto>>> GetLowStockProductsAsync()
    {
        var products = await _productRepository.GetLowStockProductsAsync();
        var productDtos = _mapper.Map<IEnumerable<ProductDto>>(products);
        return ApiResponse<IEnumerable<ProductDto>>.SuccessResult(productDtos);
    }

    public async Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto createProductDto)
    {
        if (await _productRepository.SkuExistsAsync(createProductDto.Sku))
            return ApiResponse<ProductDto>.ErrorResult("SKU já existe");

        var product = _mapper.Map<Product>(createProductDto);
        var createdProduct = await _productRepository.AddAsync(product);
        var productDto = _mapper.Map<ProductDto>(createdProduct);

        // Publicar evento de produto criado
        await _messageBus.PublishAsync(new { ProductId = createdProduct.Id, Action = "ProductCreated" }, "inventory.product.created");

        return ApiResponse<ProductDto>.SuccessResult(productDto, "Produto criado com sucesso");
    }

    public async Task<ApiResponse<ProductDto>> UpdateAsync(Guid id, UpdateProductDto updateProductDto)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
            return ApiResponse<ProductDto>.ErrorResult("Produto não encontrado");

        _mapper.Map(updateProductDto, product);
        product.UpdatedAt = DateTime.UtcNow;

        var updatedProduct = await _productRepository.UpdateAsync(product);
        var productDto = _mapper.Map<ProductDto>(updatedProduct);

        // Publicar evento de produto atualizado
        await _messageBus.PublishAsync(new { ProductId = updatedProduct.Id, Action = "ProductUpdated" }, "inventory.product.updated");

        return ApiResponse<ProductDto>.SuccessResult(productDto, "Produto atualizado com sucesso");
    }

    public async Task<ApiResponse> UpdateStockAsync(Guid id, UpdateStockDto updateStockDto)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null)
            return ApiResponse.ErrorResult("Produto não encontrado");

        product.UpdateQuantity(updateStockDto.Quantity);
        await _productRepository.UpdateAsync(product);

        // Publicar evento de estoque atualizado
        await _messageBus.PublishAsync(new 
        { 
            ProductId = product.Id, 
            NewQuantity = product.Quantity,
            IsLowStock = product.IsLowStock(),
            Action = "StockUpdated" 
        }, "inventory.stock.updated");

        return ApiResponse.SuccessResult("Estoque atualizado com sucesso");
    }

    public async Task<ApiResponse> DeleteAsync(Guid id)
    {
        if (!await _productRepository.ExistsAsync(id))
            return ApiResponse.ErrorResult("Produto não encontrado");

        await _productRepository.DeleteAsync(id);

        // Publicar evento de produto removido
        await _messageBus.PublishAsync(new { ProductId = id, Action = "ProductDeleted" }, "inventory.product.deleted");

        return ApiResponse.SuccessResult("Produto removido com sucesso");
    }

    public async Task<ApiResponse> ReserveStockAsync(Guid productId, int quantity)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
            return ApiResponse.ErrorResult("Produto não encontrado");

        try
        {
            product.ReserveStock(quantity);
            await _productRepository.UpdateAsync(product);

            // Publicar evento de estoque reservado
            await _messageBus.PublishAsync(new 
            { 
                ProductId = productId, 
                ReservedQuantity = quantity,
                RemainingStock = product.Quantity,
                Action = "StockReserved" 
            }, "inventory.stock.reserved");

            return ApiResponse.SuccessResult("Estoque reservado com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }

    public async Task<ApiResponse> ReleaseStockAsync(Guid productId, int quantity)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
            return ApiResponse.ErrorResult("Produto não encontrado");

        try
        {
            product.ReleaseStock(quantity);
            await _productRepository.UpdateAsync(product);

            // Publicar evento de estoque liberado
            await _messageBus.PublishAsync(new 
            { 
                ProductId = productId, 
                ReleasedQuantity = quantity,
                CurrentStock = product.Quantity,
                Action = "StockReleased" 
            }, "inventory.stock.released");

            return ApiResponse.SuccessResult("Estoque liberado com sucesso");
        }
        catch (Exception ex)
        {
            return ApiResponse.ErrorResult(ex.Message);
        }
    }
}
