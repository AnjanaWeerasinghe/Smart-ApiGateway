# 🚪 Intelligent .NET API Gateway

An enterprise-grade API Gateway built with ASP.NET Core that provides intelligent request routing, authentication, rate limiting, and cost tracking.

## 🎯 Features

✅ **YARP Reverse Proxy** - Routes requests to appropriate backend services  
✅ **JWT Authentication** - Secure token-based authentication  
✅ **RBAC** - Role-Based Access Control (Free, Premium, Enterprise, Admin)  
✅ **Rate Limiting** - Redis-backed rate limiting per user  
✅ **Difficulty Scoring** - Intelligent request complexity analysis  
✅ **Smart Routing** - Routes to cheap/medium/expensive services based on difficulty  
✅ **Cost Tracking** - Per-request cost calculation and tracking  
✅ **Budget Management** - Monthly budget limits per user tier  
✅ **Swagger UI** - Full API documentation  

## 🏗️ Architecture

```
                         ┌─────────────────────┐
                         │      Client         │
                         └──────────┬──────────┘
                                    │
                         ┌──────────▼──────────┐
                         │    API Gateway      │
                         │  (ASP.NET Core)     │
                         │                     │
                         │  ├─ JWT Auth        │
                         │  ├─ RBAC            │
                         │  ├─ Rate Limiting   │
                         │  ├─ Difficulty      │
                         │  │  Scoring         │
                         │  ├─ Cost Tracking   │
                         │  └─ YARP Proxy      │
                         └──────────┬──────────┘
                                    │
              ┌─────────────────────┼─────────────────────┐
              │                     │                     │
    ┌─────────▼─────────┐ ┌────────▼────────┐ ┌─────────▼─────────┐
    │  Simple Service   │ │ Medium Service  │ │  Complex Service  │
    │   (Port 6001)     │ │  (Port 6501)    │ │   (Port 7001)     │
    │                   │ │                 │ │                   │
    │  Difficulty: 1-3  │ │ Difficulty: 4-6 │ │  Difficulty: 7-10 │
    └───────────────────┘ └─────────────────┘ └───────────────────┘
```

## 🧰 Tech Stack

| Component     | Technology              |
| ------------- | ----------------------- |
| API Gateway   | ASP.NET Core 8.0        |
| Reverse Proxy | YARP                    |
| Auth          | JWT Bearer              |
| Rate Limiting | Redis                   |
| Database      | SQL Server / PostgreSQL |
| ORM           | Entity Framework Core   |
| Docs          | Swagger / OpenAPI       |

## 📁 Project Structure

```
ApiGateway/
├── Controllers/
│   ├── AuthController.cs      # Login, Register, Token refresh
│   ├── UsageController.cs     # Usage stats & history
│   ├── AdminController.cs     # Admin operations
│   └── HealthController.cs    # Health checks
├── Middleware/
│   ├── RateLimitMiddleware.cs        # Redis rate limiting
│   ├── CostTrackingMiddleware.cs     # Usage cost tracking
│   ├── DifficultyScoringMiddleware.cs # Request scoring
│   ├── BudgetCheckMiddleware.cs      # Budget enforcement
│   └── ExceptionHandlingMiddleware.cs # Global error handling
├── Auth/
│   ├── JwtService.cs          # JWT token generation
│   ├── RbacPolicies.cs        # Role policies
│   └── PasswordService.cs     # Password hashing
├── Models/
│   ├── User.cs                # User entity
│   ├── UsageRecord.cs         # Usage tracking
│   ├── ApiKey.cs              # API keys
│   └── DTOs/                  # Data transfer objects
├── Services/
│   ├── DifficultyScorer.cs    # Request scoring logic
│   ├── CostCalculator.cs      # Cost calculation
│   ├── UsageService.cs        # Usage data access
│   └── RateLimitService.cs    # Rate limit operations
├── Data/
│   └── AppDbContext.cs        # EF Core context
├── Program.cs                 # App configuration
└── appsettings.json           # Configuration
```

## 🚀 Getting Started

### Prerequisites

- .NET 8.0 SDK
- SQL Server (or SQL Server LocalDB)
- Redis (optional - rate limiting degrades gracefully)
- Docker (optional)

### Quick Start

1. **Clone and navigate to the project**
   ```bash
   cd ApiGateway
   ```

2. **Start Redis (optional)**
   ```bash
   docker run -d -p 6379:6379 redis:alpine
   ```

3. **Run all services**

   Terminal 1 - API Gateway:
   ```bash
   cd ApiGateway
   dotnet run
   ```

   Terminal 2 - Simple Service:
   ```bash
   cd Microservices/SimpleService
   dotnet run
   ```

   Terminal 3 - Medium Service:
   ```bash
   cd Microservices/MediumService
   dotnet run
   ```

   Terminal 4 - Complex Service:
   ```bash
   cd Microservices/ComplexService
   dotnet run
   ```

4. **Access Swagger UI**
   
   Open: https://localhost:5001/swagger

## 📊 API Endpoints

### Authentication
| Method | Endpoint          | Description         |
| ------ | ----------------- | ------------------- |
| POST   | /api/auth/register | Register new user   |
| POST   | /api/auth/login    | Login & get JWT     |
| POST   | /api/auth/refresh  | Refresh JWT token   |

### Usage & Stats
| Method | Endpoint              | Description              |
| ------ | --------------------- | ------------------------ |
| GET    | /api/usage/summary    | Get usage summary        |
| GET    | /api/usage/history    | Get usage history        |
| GET    | /api/usage/recent     | Get recent requests      |
| GET    | /api/usage/spend      | Get monthly spend        |

### Admin (Admin role required)
| Method | Endpoint                        | Description          |
| ------ | ------------------------------- | -------------------- |
| GET    | /api/admin/users                | List all users       |
| PUT    | /api/admin/users/{id}/role      | Update user role     |
| POST   | /api/admin/users/{name}/reset-rate-limit | Reset rate limit |
| GET    | /api/admin/stats                | System statistics    |

### Health
| Method | Endpoint          | Description          |
| ------ | ----------------- | -------------------- |
| GET    | /health           | Basic health check   |
| GET    | /health/detailed  | Detailed health info |

## 🔐 User Roles & Limits

| Role       | Rate Limit | Max Difficulty | Monthly Budget | Discount |
| ---------- | ---------- | -------------- | -------------- | -------- |
| Free       | 60/min     | 3              | $10            | 0%       |
| Premium    | 300/min    | 7              | $100           | 10%      |
| Enterprise | 1200/min   | 10             | $1000          | 25%      |
| Admin      | 6000/min   | 10             | $10000         | 100%     |

## 💰 Cost Calculation

Request cost is based on difficulty score:

| Difficulty | Multiplier | Example Cost |
| ---------- | ---------- | ------------ |
| 1          | 0.5x       | $0.0005      |
| 3          | 1.0x       | $0.003       |
| 5          | 2.0x       | $0.01        |
| 7          | 5.0x       | $0.035       |
| 10         | 20.0x      | $0.20        |

## 🧪 Testing Examples

### Register a new user
```bash
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"testuser","email":"test@example.com","password":"Test@123"}'
```

### Login
```bash
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"testuser","password":"Test@123"}'
```

### Make authenticated request
```bash
curl https://localhost:5001/summary/1 \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

### Check usage
```bash
curl https://localhost:5001/api/usage/summary \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

## 🐳 Docker Support

```bash
docker-compose up -d
```

## 📈 Response Headers

Every proxied request includes these headers:

| Header                | Description                    |
| --------------------- | ------------------------------ |
| X-RateLimit-Limit     | Rate limit cap                 |
| X-RateLimit-Remaining | Remaining requests             |
| X-RateLimit-Reset     | Seconds until reset            |
| X-Request-Cost        | Cost of this request           |
| X-Request-Difficulty  | Difficulty score (1-10)        |

## 🚀 Production Considerations

- [ ] Use Azure Key Vault for secrets
- [ ] Enable Redis Sentinel/Cluster for HA
- [ ] Add Prometheus metrics
- [ ] Configure proper CORS policies
- [ ] Set up health check probes
- [ ] Add circuit breaker (Polly)
- [ ] Enable distributed tracing (OpenTelemetry)

## 📝 License

MIT License

---

Built with ❤️ using .NET 8 and YARP
