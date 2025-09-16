# Desafio Avanade - Microserviços E-commerce

Este projeto implementa uma arquitetura de microserviços para um sistema de e-commerce utilizando .NET 8, seguindo os princípios de Clean Architecture e Domain-Driven Design.

## 🏗️ Arquitetura

O sistema é composto pelos seguintes componentes:

- **API Gateway**: Ponto de entrada único usando Ocelot
- **Microserviço de Estoque (Inventory)**: Gerenciamento de produtos e estoque
- **Microserviço de Vendas (Sales)**: Gestão de pedidos e vendas
- **Componentes Compartilhados**: Autenticação JWT, Messaging, Logging

## 🚀 Tecnologias Utilizadas

- **.NET 8.0**
- **Entity Framework Core** - ORM
- **SQL Server** - Banco de dados
- **RabbitMQ** - Message Broker
- **JWT** - Autenticação
- **Ocelot** - API Gateway
- **Serilog** - Logging estruturado
- **AutoMapper** - Mapeamento de objetos
- **xUnit** - Testes unitários
- **Docker & Docker Compose** - Containerização

## 📁 Estrutura do Projeto

```
EcommerceMicroservices/
├── src/
│   ├── ApiGateway/                    # API Gateway com Ocelot
│   ├── Services/
│   │   ├── Inventory/                 # Microserviço de Estoque
│   │   │   ├── Inventory.API/         # Controllers e configuração
│   │   │   ├── Inventory.Application/ # Serviços de aplicação e DTOs
│   │   │   ├── Inventory.Domain/      # Entidades e interfaces
│   │   │   └── Inventory.Infrastructure/ # Repositórios e dados
│   │   └── Sales/                     # Microserviço de Vendas
│   │       ├── Sales.API/
│   │       ├── Sales.Application/
│   │       ├── Sales.Domain/
│   │       └── Sales.Infrastructure/
│   └── Shared/                        # Componentes compartilhados
│       ├── Shared.Common/            # Modelos, JWT, Messaging
│       └── Shared.Infrastructure/    # Logging e configuração
├── tests/                            # Testes unitários
│   ├── Inventory.Tests/
│   └── Sales.Tests/
└── docker-compose.yml               # Orquestração de containers
```

## 🛠️ Como Executar

### Pré-requisitos

- .NET 8.0 SDK
- Docker Desktop
- SQL Server (ou usar o container do Docker)

### Executar com Docker Compose

1. Clone o repositório:
```bash
git clone <https://github.com/Jessicac30/desafio-avanade.git>
cd desafio-avanade
```

2. Execute com Docker Compose:
```bash
docker-compose up -d
```

3. Aguarde a inicialização de todos os serviços:
   - **API Gateway**: http://localhost:5000
   - **Inventory API**: http://localhost:5001
   - **Sales API**: http://localhost:5002
   - **SQL Server**: localhost:1433
   - **RabbitMQ Management**: http://localhost:15672 (guest/guest)

### Executar Localmente

1. Inicie o SQL Server e RabbitMQ:
```bash
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=YourStrong!Passw0rd" -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest
docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

2. Execute cada microserviço:
```bash
# API Gateway
cd src/ApiGateway
dotnet run

# Inventory Service
cd src/Services/Inventory/Inventory.API
dotnet run

# Sales Service
cd src/Services/Sales/Sales.API
dotnet run
```

## 📚 APIs Disponíveis

### API Gateway (Port 5000)
- Roteamento para todos os microserviços
- Autenticação JWT centralizada

### Inventory API (Port 5001)
- `GET /api/products` - Listar produtos
- `GET /api/products/{id}` - Buscar produto por ID
- `GET /api/products/sku/{sku}` - Buscar produto por SKU
- `POST /api/products` - Criar produto
- `PUT /api/products/{id}` - Atualizar produto
- `PATCH /api/products/{id}/stock` - Atualizar estoque
- `POST /api/products/{id}/reserve` - Reservar estoque
- `POST /api/products/{id}/release` - Liberar estoque
- `DELETE /api/products/{id}` - Remover produto

### Sales API (Port 5002)
- `GET /api/orders` - Listar pedidos
- `GET /api/orders/{id}` - Buscar pedido por ID
- `GET /api/orders/customer/{customerId}` - Pedidos por cliente
- `POST /api/orders` - Criar pedido
- `PUT /api/orders/{id}` - Atualizar pedido
- `POST /api/orders/{id}/items` - Adicionar item ao pedido
- `POST /api/orders/{id}/confirm` - Confirmar pedido
- `POST /api/orders/{id}/complete` - Finalizar pedido
- `POST /api/orders/{id}/cancel` - Cancelar pedido

## 🔐 Autenticação

O sistema utiliza JWT Bearer tokens. Para autenticar:

1. Obtenha um token JWT (implementação de autenticação pode ser adicionada)
2. Inclua o token no header das requisições:
```
Authorization: Bearer <seu-token-jwt>
```

## 📊 Monitoramento

- **Logs**: Serilog com saída para console e arquivos
- **RabbitMQ Management**: Interface web em http://localhost:15672
- **Swagger UI**: Documentação da API em cada serviço

## 🧪 Testes

Execute os testes unitários:

```bash
# Todos os testes
dotnet test

# Testes do Inventory
dotnet test tests/Inventory.Tests/

# Testes do Sales
dotnet test tests/Sales.Tests/
```

## 🔄 Messaging

O sistema utiliza RabbitMQ para comunicação assíncrona entre microserviços:

- **Eventos de Estoque**: Criação, atualização, reserva e liberação
- **Eventos de Vendas**: Criação, confirmação e cancelamento de pedidos
- **Integração**: Vendas → Estoque para validação de disponibilidade

## 🏛️ Padrões Implementados

- **Clean Architecture**: Separação em camadas Domain, Application, Infrastructure e API
- **CQRS**: Command Query Responsibility Segregation
- **Domain Events**: Comunicação via eventos de domínio
- **Repository Pattern**: Abstração da camada de dados
- **Unit of Work**: Controle de transações
- **Dependency Injection**: Inversão de controle

## 🚧 Próximas Implementações

- [ ] Autenticação e autorização completa
- [ ] Implementação de SAGA patterns
- [ ] Cache com Redis
- [ ] Métricas com Prometheus
- [ ] Testes de integração
- [ ] CI/CD pipeline
- [ ] API de notificações
- [ ] Interface web (frontend)

## 📝 Configuração

### Connection Strings

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=InventoryDB;Trusted_Connection=true;TrustServerCertificate=true;",
    "RabbitMQ": "amqp://guest:guest@localhost:5672/"
  }
}
```

### JWT Settings

```json
{
  "JwtSettings": {
    "SecretKey": "minha-chave-super-secreta-para-jwt-com-256-bits",
    "Issuer": "EcommerceMicroservices",
    "Audience": "EcommerceMicroservices",
    "ExpirationInMinutes": 60
  }
}
```

## 🤝 Contribuição

1. Faça um fork do projeto
2. Crie uma branch para sua feature (`git checkout -b feature/AmazingFeature`)
3. Commit suas mudanças (`git commit -m 'Add some AmazingFeature'`)
4. Push para a branch (`git push origin feature/AmazingFeature`)
5. Abra um Pull Request

## 📄 Licença

Este projeto está sob a licença MIT. Veja o arquivo [LICENSE](LICENSE) para mais detalhes.

---

**Desenvolvido para o Desafio Avanade** 🚀
