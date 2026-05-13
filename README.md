# RentalManagement — .NET 8 + MSSQL backend

> Mövcud FastAPI + MongoDB tətbiqindən köçürmə üçün **standalone .NET 8 skeleton**.
> Visual Studio / Rider / `dotnet` CLI ilə qura və işə sala bilərsiniz.

---

## 1) Texnologiyalar

| Layer          | Texnologiya |
| -------------- | ----------- |
| Runtime        | **.NET 8** (LTS) |
| API            | ASP.NET Core Web API |
| Data           | **Entity Framework Core 8** (SQL Server provider) |
| DB             | **Microsoft SQL Server 2019+** |
| Auth           | JWT (HS256), BCrypt.Net-Next |
| Docs           | Swashbuckle (Swagger UI) |
| Architecture   | Clean Architecture (Domain → Application → Infrastructure → WebApi) |

---

## 2) Layihə strukturu

```
RentalManagement/
├── RentalManagement.sln
└── src/
    ├── RentalManagement.Domain/          ← Entity-lər, enum-lar, base type-lar (heç bir asılılıq yoxdur)
    ├── RentalManagement.Application/     ← DTO-lar, interfeyslər (Domain-ə referans)
    ├── RentalManagement.Infrastructure/  ← EF Core, DbContext, BCrypt + JWT servisləri
    └── RentalManagement.WebApi/          ← Controller-lər, Program.cs, appsettings.json
```

---

## 3) Tələblər

* **.NET 8 SDK** — <https://dotnet.microsoft.com/download/dotnet/8.0>
* **SQL Server 2019+** (LocalDB, Express, Developer və ya Docker)
* Heç bir paylaşılan kitabxana lazım deyil — `dotnet restore` hər şeyi avtomatik endirir.

---

## 4) Quraşdırma

### 4.1. Connection string-i yenilə

`src/RentalManagement.WebApi/appsettings.json` — `ConnectionStrings:Default` dəyərini öz SQL Server-inizə uyğun yazın.

LocalDB nümunəsi:
```json
"ConnectionStrings": {
  "Default": "Server=(localdb)\\\\MSSQLLocalDB;Database=RentalManagement;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

### 4.2. JWT secret-i dəyiş

`appsettings.json` → `Jwt:Secret` (minimum 32 simvol, təsadüfi). **Production-da `appsettings.Production.json` və ya environment variable-lar istifadə edin.**

### 4.3. EF Core migration

Repository kökündə (`.sln` faylının olduğu qovluq):

```bash
# (yalnız bir dəfə) EF Core tool-u qur
dotnet tool install --global dotnet-ef

# İlk migration
dotnet ef migrations add InitialCreate \
  --project src/RentalManagement.Infrastructure \
  --startup-project src/RentalManagement.WebApi \
  --output-dir Persistence/Migrations

# Bazaya tətbiq et
dotnet ef database update \
  --project src/RentalManagement.Infrastructure \
  --startup-project src/RentalManagement.WebApi
```

> **Qeyd:** WebApi start olanda `DatabaseSeeder` avtomatik `Database.MigrateAsync()` çağırır və admin
> hesabı yaradır (`admin` / `Admin!@#` — `appsettings.json`-dan dəyişdirilə bilər).

---

## 5) İşə salma

```bash
dotnet restore
dotnet run --project src/RentalManagement.WebApi
```

Brauzerdə: <http://localhost:5000/swagger>

İlk giriş üçün:
* **Username**: `admin`
* **Password**: `Admin!@#`

---

## 6) API ilə həmin frontend

Mövcud React frontend (`/app/frontend`) `REACT_APP_BACKEND_URL` dəyişəni vasitəsilə bu yeni .NET API-ya yönləndirilə bilər — endpoint-lər (`/api/auth/login`, `/api/inventory`, `/api/contracts`, ...) eyni adlanır və eyni JSON formatda cavab qaytarır.

`frontend/.env` faylında:
```env
REACT_APP_BACKEND_URL=http://localhost:5000
```

Multi-tenancy üçün istifadəçi `x-company-id` header-ini göndərməlidir (mövcud frontend-də artıq qoyulub).

---

## 7) Endpoint xəritəsi (FastAPI → .NET)

| FastAPI | .NET Controller | Method |
| --- | --- | --- |
| `POST /api/auth/login` | AuthController | `Login` |
| `POST /api/auth/logout` | AuthController | `Logout` |
| `GET  /api/auth/me` | AuthController | `Me` |
| `GET/POST/PUT/DELETE /api/admin/companies` | AdminCompaniesController | CRUD |
| `GET/POST/PUT/DELETE /api/admin/users` | AdminUsersController | CRUD |
| `GET/POST/PUT/DELETE /api/admin/categories` | AdminCategoriesController | CRUD |
| `GET /api/admin/stats` | AdminStatsController | `Get` |
| `GET /api/companies/mine` | CompaniesController | `Mine` |
| `GET/POST/PUT/DELETE /api/inventory` + summary/contracts/expenses | InventoryController | CRUD + nested |
| `GET/POST/PUT/DELETE /api/contracts` + summary/inventory/payments | ContractsController | CRUD + nested |
| `GET/POST/PUT/DELETE /api/reservations` | ReservationsController | CRUD |
| `GET/POST/PUT/DELETE /api/payments` | PaymentsController | CRUD |
| `GET/POST/PUT/DELETE /api/expenses` | ExpensesController | CRUD |
| `GET/POST/PUT/DELETE /api/individuals` | IndividualsController | CRUD |
| `GET/POST/PUT/DELETE /api/legal-entities` | LegalEntitiesController | CRUD |
| `GET/POST/PUT/DELETE /api/expense-types` (+ `/main-categories`) | ExpenseTypesController | CRUD |
| `GET/POST/PUT/DELETE /api/cash-registers` | CashRegistersController | CRUD |
| `GET/POST/PUT/DELETE /api/events` (+ `/types`) | EventsController | CRUD + 6 fixed types |
| `GET /api/inventory/{id}/events` | InventoryController | `Events` (nested) |
| `GET /api/dashboard` | DashboardController | `Get` |
| `GET /api/reports/*` (pnl, cash-flow, balance, tax, ranking, roi, seasonal, late-interest, upcoming, overdue) | ReportsController | hər biri ayrıca action |

---

## 8) Multi-tenant və soft-delete

* Hər tenant-scoped entity `TenantEntity`-dən törəyir (`CompanyId` ilə).
* Bütün soft-delete sahələri (`IsDeleted`, `DeletedAt`, `DeletedBy`) `BaseEntity`-də. `AppDbContext` global `HasQueryFilter` qoyub silinmiş yazıları gizlədir.
* Soft-delete bərpası üçün `IgnoreQueryFilters()` istifadə olunur.
* Admin user `x-company-id` header ilə istənilən tenant-ı görür; adi user yalnız `UserCompanyAccess` cədvəlində icazəsi olan tenant-ları.

---

## 9) Sonrakı addımlar (istəyə bağlı)

* `docker-compose.yml` (MSSQL + WebApi)
* xUnit ilə `tests/` qovluğu
* FluentValidation ilə request validation-ı genişləndirmək
* Audit log-lar üçün ayrıca admin endpoint-i

---

## 10) Lisenziya

Daxili istifadə üçün — istədiyiniz kimi yenidən təşkil edin.
