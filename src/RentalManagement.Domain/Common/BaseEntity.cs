namespace RentalManagement.Domain.Common;

/// <summary>Base for all auditable + soft-deletable entities.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid? CreatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}

/// <summary>Entities scoped to a single tenant (Company).</summary>
public abstract class TenantEntity : BaseEntity
{
    public Guid CompanyId { get; set; }
}
