// Inventory.Tests/ProductServiceTests.cs
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Inventory.Domain.Entities;
using Inventory.Domain.Interfaces;
using Inventory.Application.Services;
using Inventory.Application.DTOs;
using Shared.Common.Messaging;

namespace Inventory.Tests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _mockRepository;
    private readonly Mock<IMessageBus> _mockMessageBus;
    private readonly Mock<ILogger<ProductService>> _mockLogger;
    private readonly ProductService _productService;

    public ProductServiceTests()
    {
        _mockRepository = new Mock<IProductRepository>();
        _mockMessageBus = new Mock<IMessageBus>();
        _mockLogger = new Mock<ILogger<ProductService>>();
        _productService = new ProductService(_mockRepository.Object, _mockMessageBus.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateProduct_WhenValidDataProvided()
    {
        // Arrange
        var createDto = new CreateProductDto("Test Product", "Test Description", 99.99m, 10);
        var expectedProduct = new Product
        {
            Id = Guid.NewGuid(),
            Name = createDto.Name,
            Description = createDto.Description,
            Price = createDto.Price,
            Stock = createDto.Stock
        };

        _mockRepository.Setup(x => x.CreateAsync(It.IsAny<Product>()))
            .ReturnsAsync(expectedProduct);

        // Act
        var result = await _productService.CreateAsync(createDto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedProduct.Name, result.Name);
        Assert.Equal(expectedProduct.Price, result.Price);
        Assert.Equal(expectedProduct.Stock, result.Stock);
        _mockRepository.Verify(x => x.CreateAsync(It.IsAny<Product>()), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnProduct_WhenProductExists()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var expectedProduct = new Product
        {
            Id = productId,
            Name = "Test Product",
            Description = "Test Description",
            Price = 99.99m,
            Stock = 10,
            IsActive = true
        };

        _mockRepository.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync(expectedProduct);

        // Act
        var result = await _productService.GetByIdAsync(productId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedProduct.Id, result.Id);
        Assert.Equal(expectedProduct.Name, result.Name);
        _mockRepository.Verify(x => x.GetByIdAsync(productId), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenProductDoesNotExist()
    {
        // Arrange
        var productId = Guid.NewGuid();
        _mockRepository.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync((Product?)null);

        // Act
        var result = await _productService.GetByIdAsync(productId);

        // Assert
        Assert.Null(result);
        _mockRepository.Verify(x => x.GetByIdAsync(productId), Times.Once);
    }

    [Fact]
    public async Task UpdateStockAsync_ShouldUpdateStockAndPublishEvent_WhenProductExists()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var newStock = 5;
        var existingProduct = new Product
        {
            Id = productId,
            Name = "Test Product",
            Stock = 10
        };

        _mockRepository.Setup(x => x.GetByIdAsync(productId))
            .ReturnsAsync(existingProduct);
        _mockRepository.Setup(x => x.UpdateStockAsync(productId, newStock))
            .ReturnsAsync(true);

        // Act
        var result = await _productService.UpdateStockAsync(productId, newStock);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(x => x.UpdateStockAsync(productId, newStock), Times.Once);
        _mockMessageBus.Verify(x => x.PublishAsync(It.IsAny<object>(), "stock.updated"), Times.Once);
    }

    [Fact]
    public async Task CheckStockAsync_ShouldReturnTrue_WhenStockIsAvailable()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var requiredQuantity = 5;

        _mockRepository.Setup(x => x.CheckStockAvailabilityAsync(productId, requiredQuantity))
            .ReturnsAsync(true);

        // Act
        var result = await _productService.CheckStockAsync(productId, requiredQuantity);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(x => x.CheckStockAvailabilityAsync(productId, requiredQuantity), Times.Once);
    }
}

// Sales.Tests/OrderServiceTests.cs
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Sales.Domain.Entities;
using Sales.Domain.Interfaces;
using Sales.Application.Services;
using Sales.Application.DTOs;
using Shared.Common.Messaging;

namespace Sales.Tests;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _mockRepository;
    private readonly Mock<IInventoryService> _mockInventoryService;
    private readonly Mock<IMessageBus> _mockMessageBus;
    private readonly Mock<ILogger<OrderService>> _mockLogger;
    private readonly OrderService _orderService;

    public OrderServiceTests()
    {
        _mockRepository = new Mock<IOrderRepository>();
        _mockInventoryService = new Mock<IInventoryService>();
        _mockMessageBus = new Mock<IMessageBus>();
        _mockLogger = new Mock<ILogger<OrderService>>();
        _orderService = new OrderService(
            _mockRepository.Object,
            _mockInventoryService.Object,
            _mockMessageBus.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateOrder_WhenAllConditionsAreMet()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var createDto = new CreateOrderDto(
            "customer@test.com",
            new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto(productId, 2)
            });

        var productInfo = new ProductInfo(productId, "Test Product", 50.00m, 10);
        var expectedOrder = new Order
        {
            Id = Guid.NewGuid(),
            CustomerEmail = createDto.CustomerEmail,
            Status = OrderStatus.Confirmed,
            TotalAmount = 100.00m
        };

        _mockInventoryService.Setup(x => x.GetProductInfoAsync(productId))
            .ReturnsAsync(productInfo);
        _mockInventoryService.Setup(x => x.CheckStockAvailabilityAsync(productId, 2))
            .ReturnsAsync(true);
        _mockInventoryService.Setup(x => x.ReserveStockAsync(productId, 2))
            .ReturnsAsync(true);
        _mockRepository.Setup(x => x.CreateAsync(It.IsAny<Order>()))
            .ReturnsAsync(expectedOrder);

        // Act
        var (result, errorMessage) = await _orderService.CreateAsync(createDto);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(errorMessage);
        Assert.Equal(OrderStatus.Confirmed, result.Status);
        Assert.Equal(100.00m, result.TotalAmount);
        _mockRepository.Verify(x => x.CreateAsync(It.IsAny<Order>()), Times.Once);
        _mockMessageBus.Verify(x => x.PublishAsync(It.IsAny<object>(), "order.created"), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ShouldFail_WhenProductDoesNotExist()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var createDto = new CreateOrderDto(
            "customer@test.com",
            new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto(productId, 2)
            });

        _mockInventoryService.Setup(x => x.GetProductInfoAsync(productId))
            .ReturnsAsync((ProductInfo?)null);

        // Act
        var (result, errorMessage) = await _orderService.CreateAsync(createDto);

        // Assert
        Assert.Null(result);
        Assert.Contains("not found", errorMessage);
        _mockRepository.Verify(x => x.CreateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldFail_WhenInsufficientStock()
    {
        // Arrange
        var productId = Guid.NewGuid();
        var createDto = new CreateOrderDto(
            "customer@test.com",
            new List<CreateOrderItemDto>
            {
                new CreateOrderItemDto(productId, 15) // More than available
            });

        var productInfo = new ProductInfo(productId, "Test Product", 50.00m, 10);

        _mockInventoryService.Setup(x => x.GetProductInfoAsync(productId))
            .ReturnsAsync(productInfo);
        _mockInventoryService.Setup(x => x.CheckStockAvailabilityAsync(productId, 15))
            .ReturnsAsync(false);

        // Act
        var (result, errorMessage) = await _orderService.CreateAsync(createDto);

        // Assert
        Assert.Null(result);
        Assert.Contains("Insufficient stock", errorMessage);
        _mockRepository.Verify(x => x.CreateAsync(It.IsAny<Order>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnOrder_WhenOrderExists()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var expectedOrder = new Order
        {
            Id = orderId,
            CustomerEmail = "customer@test.com",
            Status = OrderStatus.Confirmed,
            TotalAmount = 100.00m,
            Items = new List<OrderItem>
            {
                new OrderItem
                {
                    Id = Guid.NewGuid(),
                    ProductId = Guid.NewGuid(),
                    ProductName = "Test Product",
                    Quantity = 2,
                    UnitPrice = 50.00m
                }
            }
        };

        _mockRepository.Setup(x => x.GetByIdAsync(orderId))
            .ReturnsAsync(expectedOrder);

        // Act
        var result = await _orderService.GetByIdAsync(orderId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(expectedOrder.Id, result.Id);
        Assert.Equal(expectedOrder.CustomerEmail, result.CustomerEmail);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task CancelOrderAsync_ShouldCancelOrder_WhenOrderIsPending()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        var order = new Order
        {
            Id = orderId,
            Status = OrderStatus.Pending
        };

        _mockRepository.Setup(x => x.GetByIdAsync(orderId))
            .ReturnsAsync(order);
        _mockRepository.Setup(x => x.UpdateAsync(It.IsAny<Order>()))
            .ReturnsAsync(order);

        // Act
        var result = await _orderService.CancelOrderAsync(orderId);

        // Assert
        Assert.True(result);
        _mockRepository.Verify(x => x.UpdateAsync(It.Is<Order>(o => o.Status == OrderStatus.Cancelled)), Times.Once);
    }
}

// README.md
# Microserviços E-commerce

## Visão Geral

Este projeto implementa uma arquitetura de microserviços para um sistema de e-commerce, focando no gerenciamento de estoque e vendas. A solução utiliza .NET 8, Entity Framework Core, RabbitMQ para mensageria assíncrona e JWT para autenticação.

## Arquitetura

### Componentes Principais

- **API Gateway**: Ponto de entrada único usando Ocelot
- **Microserviço de Estoque**: Gerenciamento de produtos e inventário
- **Microserviço de Vendas**: Processamento de pedidos e vendas
- **RabbitMQ**: Sistema de mensageria para comunicação assíncrona
- **SQL Server**: Banco de dados relacional

### Padrões Implementados

- **Clean Architecture**: Separação clara entre camadas
- **Domain-Driven Design**: Entidades de domínio bem definidas
- **CQRS Pattern**: Separação de comandos e consultas
- **Event-Driven Architecture**: Comunicação via eventos
- **Repository Pattern**: Abstração da camada de dados
- **Dependency Injection**: Injeção de dependências

## Estrutura do Projeto

```
EcommerceMicroservices/
├── src/
│   ├── ApiGateway/
│   ├── Services/
│   │   ├── Inventory/
│   │   │   ├── Inventory.API/
│   │   │   ├── Inventory.Application/
│   │   │   ├── Inventory.Domain/
│   │   │   └── Inventory.Infrastructure/
│   │   └── Sales/
│   │       ├── Sales.API/
│   │       ├── Sales.Application/
│   │       ├── Sales.Domain/
│   │       └── Sales.Infrastructure/
│   └── Shared/
│       ├── Shared.Common/
│       └── Shared.Infrastructure/
├── tests/
│   ├── Inventory.Tests/
│   └── Sales.Tests/
└── docker-compose.yml
```

## Tecnologias Utilizadas

- **.NET 8**: Framework principal
- **ASP.NET Core**: APIs RESTful
- **Entity Framework Core**: ORM para acesso a dados
- **SQL Server**: Banco de dados relacional
- **RabbitMQ**: Message broker para comunicação assíncrona
- **JWT**: Autenticação e autorização
- **Ocelot**: API Gateway
- **Serilog**: Logging estruturado
- **xUnit**: Framework de testes
- **Moq**: Biblioteca de mocking para testes
- **Docker**: Containerização

## Como Executar

### Pré-requisitos

- .NET 8 SDK
- Docker e Docker Compose
- SQL Server (ou via Docker)
- RabbitMQ (ou via Docker)

### Executando com Docker Compose

1. Clone o repositório
2. Execute o comando:

```bash
docker-compose up -d
```

### Executando Localmente

1. Configure as strings de conexão nos `appsettings.json`
2. Execute as migrações:

```bash
dotnet ef database update --project src/Services/Inventory/Inventory.Infrastructure --startup-project src/Services/Inventory/Inventory.API
dotnet ef database update --project src/Services/Sales/Sales.Infrastructure --startup-project src/Services/Sales/Sales.API
```

3. Execute os serviços:

```bash
# API Gateway
dotnet run --project src/ApiGateway

# Inventory Service  
dotnet run --project src/Services/Inventory/Inventory.API

# Sales Service
dotnet run --project src/Services/Sales/Sales.API
```

## Endpoints da API

### Autenticação
- `POST /api/auth/login` - Fazer login
- `POST /api/auth/register` - Registrar usuário

### Produtos (Inventory)
- `GET /api/inventory/products` - Listar produtos
- `POST /api/inventory/products` - Criar produto
- `GET /api/inventory/products/{id}` - Obter produto por ID
- `PUT /api/inventory/products/{id}` - Atualizar produto
- `DELETE /api/inventory/products/{id}` - Excluir produto
- `PUT /api/inventory/products/{id}/stock` - Atualizar estoque

### Pedidos (Sales)
- `GET /api/sales/orders` - Listar pedidos
- `POST /api/sales/orders` - Criar pedido
- `GET /api/sales/orders/{id}` - Obter pedido por ID
- `GET /api/sales/orders/my-orders` - Obter pedidos do usuário
- `PUT /api/sales/orders/{id}/status` - Atualizar status do pedido
- `POST /api/sales/orders/{id}/cancel` - Cancelar pedido

## Testes

Execute os testes com:

```bash
dotnet test
```

## Monitoramento

- **Health Checks**: `/health` em cada serviço
- **RabbitMQ Management**: `http://localhost:15672` (admin/admin123)
- **Logs**: Estruturados com Serilog, salvos em arquivos e console

## Fluxo de Negócio

### Criação de Pedido

1. Cliente envia requisição para criar pedido via API Gateway
2. Sales Service valida disponibilidade dos produtos no Inventory Service
3. Se disponível, reserva o estoque e cria o pedido
4. Publica evento de pedido criado via RabbitMQ
5. Inventory Service escuta o evento e atualiza o estoque
6. Retorna confirmação para o cliente

### Atualização de Estoque

1. Administrador atualiza estoque via API Gateway
2. Inventory Service processa a atualização
3. Publica evento de estoque atualizado via RabbitMQ
4. Outros serviços podem escutar e reagir ao evento

## Configurações de Ambiente

### Development (appsettings.Development.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database={ServiceName}DB;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True",
    "RabbitMQ": "amqp://admin:admin123@localhost:5672/"
  },
  "JwtSettings": {
    "SecretKey": "your-super-secret-key-that-is-at-least-32-characters-long",
    "Issuer": "EcommerceApiGateway",
    "Audience": "EcommerceClients",
    "ExpiryInHours": "24"
  },
  "Services": {
    "InventoryService": {
      "BaseUrl": "https://localhost:7001"
    }
  }
}
```

## Segurança

### Autenticação JWT

- Todos os endpoints (exceto autenticação) requerem token JWT válido
- Tokens têm expiração configurável
- Implementação de roles para autorização granular

### Validações

- Validação de entrada em todos os endpoints
- Sanitização de dados
- Tratamento de exceções padronizado

## Performance e Escalabilidade

### Otimizações Implementadas

- **Async/Await**: Processamento assíncrono em todas as operações I/O
- **Connection Pooling**: Reutilização de conexões de banco
- **Message Queuing**: Processamento assíncrono de eventos
- **Health Checks**: Monitoramento de saúde dos serviços

### Estratégias de Escalabilidade

- **Horizontal Scaling**: Múltiplas instâncias de cada serviço
- **Database per Service**: Isolamento de dados por serviço
- **Event-Driven Communication**: Baixo acoplamento entre serviços
- **API Gateway**: Load balancing e rate limiting

## Exemplo de Uso

### 1. Registrar Usuário

```bash
curl -X POST http://localhost:7000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "user@example.com",
    "password": "Password123!",
    "fullName": "Test User"
  }'
```

### 2. Fazer Login

```bash
curl -X POST http://localhost:7000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "user@example.com",
    "password": "Password123!"
  }'
```

### 3. Criar Produto

```bash
curl -X POST http://localhost:7000/api/inventory/products \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {TOKEN}" \
  -d '{
    "name": "Smartphone XYZ",
    "description": "Latest smartphone with advanced features",
    "price": 999.99,
    "stock": 50
  }'
```

### 4. Criar Pedido

```bash
curl -X POST http://localhost:7000/api/sales/orders \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer {TOKEN}" \
  -d '{
    "customerEmail": "customer@example.com",
    "items": [
      {
        "productId": "{PRODUCT_ID}",
        "quantity": 2
      }
    ]
  }'
```

## Troubleshooting

### Problemas Comuns

1. **Erro de Conexão com Banco**
   - Verificar se SQL Server está rodando
   - Validar string de conexão
   - Executar migrações

2. **RabbitMQ não conecta**
   - Verificar se RabbitMQ está rodando
   - Validar credenciais de conexão
   - Verificar portas (5672 para AMQP, 15672 para management)

3. **Token JWT Inválido**
   - Verificar se o token não expirou
   - Validar configurações de JWT
   - Verificar header Authorization

### Logs Importantes

- Buscar por `ERROR` ou `WARN` nos logs
- Verificar logs de startup para problemas de configuração
- Monitorar logs de RabbitMQ para problemas de mensageria

## Melhorias Futuras

### Funcionalidades

- [ ] Implementar padrão Saga para transações distribuídas
- [ ] Adicionar cache distribuído (Redis)
- [ ] Implementar rate limiting
- [ ] Adicionar versionamento de API
- [ ] Implementar soft delete com auditoria
- [ ] Adicionar suporte a múltiplas moedas

### Infraestrutura

- [ ] Implementar service discovery (Consul)
- [ ] Adicionar circuit breaker pattern
- [ ] Implementar distributed tracing (Jaeger)
- [ ] Adicionar métricas (Prometheus + Grafana)
- [ ] Implementar backup automatizado
- [ ] Adicionar SSL/TLS certificates

### DevOps

- [ ] Pipeline CI/CD completo
- [ ] Testes de integração automatizados
- [ ] Deployment para Kubernetes
- [ ] Infrastructure as Code (Terraform)
- [ ] Monitoring e alertas automatizados

## Contribuição

1. Fork o projeto
2. Crie uma branch para sua feature (`git checkout -b feature/AmazingFeature`)
3. Commit suas mudanças (`git commit -m 'Add some AmazingFeature'`)
4. Push para a branch (`git push origin feature/AmazingFeature`)
5. Abra um Pull Request

## Licença

Este projeto está licenciado sob a MIT License - veja o arquivo [LICENSE](LICENSE) para detalhes.

## Contato

- **Autor**: [Seu Nome]
- **Email**: [seu.email@example.com]
- **GitHub**: [https://github.com/seuusuario]

## Referências

- [Clean Architecture](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Microservices Pattern](https://microservices.io/)
- [.NET Microservices Guide](https://docs.microsoft.com/en-us/dotnet/architecture/microservices/)
- [Event-Driven Architecture](https://microservices.io/patterns/data/event-driven-architecture.html)
- [API Gateway Pattern](https://microservices.io/patterns/apigateway.html)