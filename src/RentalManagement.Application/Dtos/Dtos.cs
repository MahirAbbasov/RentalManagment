using RentalManagement.Domain.Enums;

namespace RentalManagement.Application.Dtos;

// ----- Auth -----
public record LoginRequest(string Username, string Password);
public record LoginResponse(Guid Id, string Username, string? FullName, string Role,
    List<Guid> CompanyIds, bool IsActive, string Token);
public record CurrentUserDto(Guid Id, string Username, string? FullName, string Role,
    List<Guid> CompanyIds, bool IsActive);

// ----- Company -----
public record CompanyDto(Guid Id, string Name, string? Tin, string? Address, string? Phone, string? Email, DateTime CreatedAt);
public record CompanyUpsert(string Name, string? Tin, string? Address, string? Phone, string? Email);

// ----- User (Admin) -----
public record UserDto(Guid Id, string Username, string? FullName, string Role,
    List<Guid> CompanyIds, bool IsActive, DateTime CreatedAt, DateTime? LastLoginAt);
public record UserCreate(string Username, string Password, string? FullName, string Role,
    List<Guid> CompanyIds, bool IsActive = true);
public record UserUpdate(string? Password, string? FullName, string? Role,
    List<Guid>? CompanyIds, bool? IsActive);

// ----- Category -----
public record CategoryDto(Guid Id, string MainGroup, string SubGroup);
public record CategoryUpsert(string MainGroup, string SubGroup);

// ----- Inventory -----
public record InventoryDto(Guid Id, string Code, string Name, Guid? CategoryId,
    decimal Value, string? Details, List<string> Photos, DateTime CreatedAt, bool Deleted);
public record InventoryUpsert(string Code, string Name, Guid? CategoryId, decimal Value,
    string? Details, List<string>? Photos);
public record InventorySummaryDto(int ContractsCount, decimal RentedTotal, decimal PaymentsTotal,
    decimal ExpensesTotal, decimal Profit);

// ----- Individual / Legal -----
public record IndividualDto(Guid Id, string FirstName, string LastName, string? FatherName,
    string? Fin, string? IdCardSerial, string? Mobile, string? Email, string? Address,
    string Status, string Group, DateTime CreatedAt);
public record IndividualUpsert(string FirstName, string LastName, string? FatherName,
    string? Fin, string? IdCardSerial, string? Mobile, string? Email, string? Address,
    string Status = "active", string Group = "regular");

public record LegalEntityDto(Guid Id, string Name, string? Tin, string? Director, string? Mobile,
    string? Email, string? Address, string? BankDetails, string Classification, DateTime CreatedAt);
public record LegalEntityUpsert(string Name, string? Tin, string? Director, string? Mobile,
    string? Email, string? Address, string? BankDetails, string Classification = "private");

// ----- Expense Type / Cash Register -----
public record ExpenseTypeDto(Guid Id, string Name, string MainCategory, string? Note);
public record ExpenseTypeUpsert(string Name, string MainCategory, string? Note);
public record CashRegisterDto(Guid Id, string Name, string Currency, string? Note);
public record CashRegisterUpsert(string Name, string Currency, string? Note);

// ----- Contract / Reservation / Payment / Expense -----
public record ContractItemDto(Guid InventoryId, decimal Price);
public record ContractDto(Guid Id, string ContractNumber, DateOnly ContractDate, string CustomerType,
    Guid CustomerId, List<ContractItemDto> Items, DateOnly StartDate, DateOnly EndDate,
    string RentalType, decimal TotalAmount, decimal Prepayment, decimal Deposit,
    string RecurringDate, string? Note, string Status, DateTime CreatedAt, bool Deleted);
public record ContractUpsert(DateOnly ContractDate, string CustomerType, Guid CustomerId,
    List<ContractItemDto> Items, DateOnly StartDate, DateOnly EndDate, string RentalType,
    decimal Prepayment, decimal Deposit, string RecurringDate, string? Note, string Status);
public record ContractSummaryDto(decimal TotalAmount, decimal Prepayment, decimal Paid,
    decimal Debt, int Days, int ItemsCount, string Status);

public record ReservationDto(Guid Id, string ReservationCode, string CustomerType, Guid CustomerId,
    Guid? InventoryId, DateOnly ReservationDate, int DurationDays, decimal ProposedAmount,
    string? Note, DateTime CreatedAt, bool Deleted);
public record ReservationUpsert(string CustomerType, Guid CustomerId, Guid? InventoryId,
    DateOnly ReservationDate, int DurationDays, decimal ProposedAmount, string? Note);

public record PaymentDto(Guid Id, string PaymentNumber, DateOnly PaymentDate, Guid ContractId,
    decimal Amount, Guid CashRegisterId, string? Note, DateTime CreatedAt);
public record PaymentUpsert(DateOnly PaymentDate, Guid ContractId, decimal Amount,
    Guid CashRegisterId, string? Note);

public record ExpenseDto(Guid Id, DateOnly ExpenseDate, Guid InventoryId, Guid ExpenseTypeId,
    decimal Amount, Guid CashRegisterId, string? Note, DateTime CreatedAt);
public record ExpenseUpsert(DateOnly ExpenseDate, Guid InventoryId, Guid ExpenseTypeId,
    decimal Amount, Guid CashRegisterId, string? Note);

// ----- Event -----
public record EventDto(Guid Id, string EventCode, Guid InventoryId, string EventType,
    DateOnly EventDate, string? Description, string? ResponsiblePerson, string? Note,
    DateTime CreatedAt, bool Deleted);
public record EventUpsert(Guid InventoryId, string EventType, DateOnly EventDate,
    string? Description, string? ResponsiblePerson, string? Note);

// ----- Dashboards / Reports -----
public record AdminStatsDto(int TotalUsers, int TotalCompanies, int Dau, int Mau, int Yau,
    List<DailyCount> LoginSeries);
public record DailyCount(string Date, int Count);

public record UserDashboardDto(int TotalInventory, int TotalContracts, int ActiveContracts,
    decimal TotalPayments, decimal TotalExpenses, decimal Profit, int TotalReservations);

public record PnlDto(decimal Income, decimal Expense, decimal Profit);
public record CashRegisterReport(Guid CashRegisterId, string Name, string Currency,
    decimal In, decimal Out, decimal Balance);
public record ExpenseTypeReport(Guid ExpenseTypeId, string Name, decimal Amount);
public record CashFlowRow(string Month, decimal In, decimal Out, decimal Net);
public record BalanceDto(decimal AssetsInventoryValue, decimal Income, decimal Expense, decimal Receivables);
public record TaxDto(decimal Income, decimal Expense, decimal Profit, decimal TaxRate, decimal TaxAmount);
public record CustomerRankDto(string CustomerType, Guid CustomerId, string Name, int Contracts, decimal Total);
public record InventoryRoiDto(Guid Id, string Code, string Name, decimal Value,
    decimal Revenue, decimal Expense, decimal Profit, decimal Roi);
public record SeasonalRow(string Month, int Contracts);
public record LateInterestDto(Guid ContractId, string ContractNumber, DateOnly EndDate,
    int DaysLate, decimal Debt, decimal Interest);
public record UpcomingPaymentDto(Guid ContractId, string ContractNumber, DateOnly EndDate, decimal TotalAmount);
public record OverdueDto(Guid ContractId, string ContractNumber, DateOnly EndDate, decimal Debt);
