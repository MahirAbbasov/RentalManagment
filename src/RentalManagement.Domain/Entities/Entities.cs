using RentalManagement.Domain.Common;
using RentalManagement.Domain.Enums;

namespace RentalManagement.Domain.Entities;

public class Company : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Tin { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }

    public ICollection<UserCompanyAccess> UserAccesses { get; set; } = new List<UserCompanyAccess>();
}

public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;     // unique, lower-case
    public string PasswordHash { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public UserRole Role { get; set; } = UserRole.User;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }

    public ICollection<UserCompanyAccess> CompanyAccesses { get; set; } = new List<UserCompanyAccess>();
}

/// <summary>Join table — which companies a user can access.</summary>
public class UserCompanyAccess
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
}

public class InventoryCategory : BaseEntity
{
    public string MainGroup { get; set; } = string.Empty;
    public string SubGroup { get; set; } = string.Empty;
}

public class Inventory : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public InventoryCategory? Category { get; set; }
    public decimal Value { get; set; }
    public string? Details { get; set; }
    /// <summary>JSON array of base64 image strings.</summary>
    public string PhotosJson { get; set; } = "[]";
}

public class Individual : TenantEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? FatherName { get; set; }
    public string? Fin { get; set; }
    public string? IdCardSerial { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public IndividualStatus Status { get; set; } = IndividualStatus.Active;
    public IndividualGroup Group { get; set; } = IndividualGroup.Regular;
    public string FilesJson { get; set; } = "[]";
}

public class LegalEntity : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Tin { get; set; }
    public string? Director { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? BankDetails { get; set; }
    public LegalClassification Classification { get; set; } = LegalClassification.Private;
}

public class ExpenseType : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string MainCategory { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public class CashRegister : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public Currency Currency { get; set; } = Currency.AZN;
    public string? Note { get; set; }
}

public class Contract : TenantEntity
{
    public string ContractNumber { get; set; } = string.Empty; // auto-generated
    public DateOnly ContractDate { get; set; }
    public CustomerType CustomerType { get; set; }
    public Guid CustomerId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public RentalType RentalType { get; set; } = RentalType.Daily;
    public decimal TotalAmount { get; set; }
    public decimal Prepayment { get; set; }
    public decimal Deposit { get; set; }
    public RecurringDate RecurringDate { get; set; } = RecurringDate.ContractDate;
    public string? Note { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Active;

    public ICollection<ContractItem> Items { get; set; } = new List<ContractItem>();
}

public class ContractItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ContractId { get; set; }
    public Contract Contract { get; set; } = null!;
    public Guid InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;
    public decimal Price { get; set; }
}

public class Reservation : TenantEntity
{
    public string ReservationCode { get; set; } = string.Empty; // auto-generated
    public CustomerType CustomerType { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? InventoryId { get; set; }
    public Inventory? Inventory { get; set; }
    public DateOnly ReservationDate { get; set; }
    public int DurationDays { get; set; }
    public decimal ProposedAmount { get; set; }
    public string? Note { get; set; }
}

public class Payment : TenantEntity
{
    public string PaymentNumber { get; set; } = string.Empty; // auto-generated
    public DateOnly PaymentDate { get; set; }
    public Guid ContractId { get; set; }
    public Contract Contract { get; set; } = null!;
    public decimal Amount { get; set; }
    public Guid CashRegisterId { get; set; }
    public CashRegister CashRegister { get; set; } = null!;
    public string? Note { get; set; }
}

public class Expense : TenantEntity
{
    public DateOnly ExpenseDate { get; set; }
    public Guid InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;
    public Guid ExpenseTypeId { get; set; }
    public ExpenseType ExpenseType { get; set; } = null!;
    public decimal Amount { get; set; }
    public Guid CashRegisterId { get; set; }
    public CashRegister CashRegister { get; set; } = null!;
    public string? Note { get; set; }
}

public class Event : TenantEntity
{
    public string EventCode { get; set; } = string.Empty; // auto-generated E-YYYY-NNNNN
    public Guid InventoryId { get; set; }
    public Inventory Inventory { get; set; } = null!;
    /// <summary>One of EVENT_TYPES: Qəza, Təmir, Servis, Sığorta hadisəsi, Yoxlama, Digər.</summary>
    public string EventType { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; }
    public string? Description { get; set; }
    public string? ResponsiblePerson { get; set; }
    public string? Note { get; set; }
}

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? UserId { get; set; }
    public string? Username { get; set; }
    public string Action { get; set; } = string.Empty;    // create | update | delete | login | logout | login_failed
    public string Entity { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? Ip { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
    public string ExtraJson { get; set; } = "{}";
}