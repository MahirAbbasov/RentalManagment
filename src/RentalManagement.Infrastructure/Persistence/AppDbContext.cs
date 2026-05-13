using Microsoft.EntityFrameworkCore;
using RentalManagement.Domain.Common;
using RentalManagement.Domain.Entities;

namespace RentalManagement.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompanyAccess> UserCompanyAccesses => Set<UserCompanyAccess>();
    public DbSet<InventoryCategory> InventoryCategories => Set<InventoryCategory>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Individual> Individuals => Set<Individual>();
    public DbSet<LegalEntity> LegalEntities => Set<LegalEntity>();
    public DbSet<ExpenseType> ExpenseTypes => Set<ExpenseType>();
    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractItem> ContractItems => Set<ContractItem>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        // ---------- Users ----------
        mb.Entity<User>(e =>
        {
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(64).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(128);
            e.Property(x => x.LastLoginIp).HasMaxLength(64);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
        });

        // ---------- Companies ----------
        mb.Entity<Company>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(255).IsRequired();
            e.Property(x => x.Tin).HasMaxLength(32);
            e.Property(x => x.Phone).HasMaxLength(64);
            e.Property(x => x.Email).HasMaxLength(128);
            e.Property(x => x.Address).HasMaxLength(512);
            e.HasIndex(x => x.Name);
        });

        // ---------- UserCompanyAccess (many-to-many) ----------
        mb.Entity<UserCompanyAccess>(e =>
        {
            e.HasKey(x => new { x.UserId, x.CompanyId });
            e.HasOne(x => x.User).WithMany(u => u.CompanyAccesses).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Company).WithMany(c => c.UserAccesses).HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Inventory Categories ----------
        mb.Entity<InventoryCategory>(e =>
        {
            e.Property(x => x.MainGroup).HasMaxLength(128).IsRequired();
            e.Property(x => x.SubGroup).HasMaxLength(128).IsRequired();
            e.HasIndex(x => new { x.MainGroup, x.SubGroup });
        });

        // ---------- Inventory ----------
        mb.Entity<Inventory>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(64).IsRequired();
            e.Property(x => x.Name).HasMaxLength(255).IsRequired();
            e.Property(x => x.Value).HasColumnType("decimal(18,2)");
            e.Property(x => x.Details).HasMaxLength(2000);
            e.Property(x => x.PhotosJson).HasColumnType("nvarchar(max)");
            e.HasIndex(x => new { x.CompanyId, x.Code });
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
        });

        // ---------- Individuals ----------
        mb.Entity<Individual>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(128).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(128).IsRequired();
            e.Property(x => x.FatherName).HasMaxLength(128);
            e.Property(x => x.Fin).HasMaxLength(32);
            e.Property(x => x.IdCardSerial).HasMaxLength(32);
            e.Property(x => x.Mobile).HasMaxLength(32);
            e.Property(x => x.Email).HasMaxLength(128);
            e.Property(x => x.Address).HasMaxLength(512);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Group).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.FilesJson).HasColumnType("nvarchar(max)");
            e.HasIndex(x => x.CompanyId);
        });

        // ---------- Legal Entities ----------
        mb.Entity<LegalEntity>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(255).IsRequired();
            e.Property(x => x.Tin).HasMaxLength(32);
            e.Property(x => x.Director).HasMaxLength(128);
            e.Property(x => x.Mobile).HasMaxLength(32);
            e.Property(x => x.Email).HasMaxLength(128);
            e.Property(x => x.Address).HasMaxLength(512);
            e.Property(x => x.BankDetails).HasMaxLength(1000);
            e.Property(x => x.Classification).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => x.CompanyId);
        });

        // ---------- Expense Types / Cash Registers ----------
        mb.Entity<ExpenseType>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(128).IsRequired();
            e.Property(x => x.MainCategory).HasMaxLength(64).IsRequired();
            e.Property(x => x.Note).HasMaxLength(512);
            e.HasIndex(x => x.CompanyId);
        });
        mb.Entity<CashRegister>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(128).IsRequired();
            e.Property(x => x.Currency).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.Note).HasMaxLength(512);
            e.HasIndex(x => x.CompanyId);
        });

        // ---------- Contracts ----------
        mb.Entity<Contract>(e =>
        {
            e.Property(x => x.ContractNumber).HasMaxLength(32).IsRequired();
            e.Property(x => x.CustomerType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.RentalType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.RecurringDate).HasConversion<string>().HasMaxLength(24);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Prepayment).HasColumnType("decimal(18,2)");
            e.Property(x => x.Deposit).HasColumnType("decimal(18,2)");
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.CompanyId, x.ContractNumber }).IsUnique();
        });

        mb.Entity<ContractItem>(e =>
        {
            e.Property(x => x.Price).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.Contract).WithMany(c => c.Items).HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Inventory).WithMany().HasForeignKey(x => x.InventoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.InventoryId);
        });

        // ---------- Reservations ----------
        mb.Entity<Reservation>(e =>
        {
            e.Property(x => x.ReservationCode).HasMaxLength(32).IsRequired();
            e.Property(x => x.CustomerType).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.ProposedAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.CompanyId, x.ReservationCode }).IsUnique();
            e.HasOne(x => x.Inventory).WithMany().HasForeignKey(x => x.InventoryId).OnDelete(DeleteBehavior.SetNull);
        });

        // ---------- Payments ----------
        mb.Entity<Payment>(e =>
        {
            e.Property(x => x.PaymentNumber).HasMaxLength(32).IsRequired();
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.CompanyId, x.PaymentNumber }).IsUnique();
            e.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CashRegister).WithMany().HasForeignKey(x => x.CashRegisterId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Expenses ----------
        mb.Entity<Expense>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => x.CompanyId);
            e.HasOne(x => x.Inventory).WithMany().HasForeignKey(x => x.InventoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ExpenseType).WithMany().HasForeignKey(x => x.ExpenseTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CashRegister).WithMany().HasForeignKey(x => x.CashRegisterId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Events ----------
        mb.Entity<Event>(e =>
        {
            e.Property(x => x.EventCode).HasMaxLength(32).IsRequired();
            e.Property(x => x.EventType).HasMaxLength(32).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.ResponsiblePerson).HasMaxLength(128);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.CompanyId, x.EventCode }).IsUnique();
            e.HasIndex(x => new { x.CompanyId, x.InventoryId });
            e.HasOne(x => x.Inventory).WithMany().HasForeignKey(x => x.InventoryId).OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Audit Logs ----------
        mb.Entity<AuditLog>(e =>
        {
            e.Property(x => x.Action).HasMaxLength(32);
            e.Property(x => x.Entity).HasMaxLength(64);
            e.Property(x => x.Username).HasMaxLength(64);
            e.Property(x => x.Ip).HasMaxLength(64);
            e.Property(x => x.ExtraJson).HasColumnType("nvarchar(max)");
            e.HasIndex(x => x.At);
        });

        // Global filter: hide soft-deleted records
        mb.Entity<User>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Company>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<InventoryCategory>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Inventory>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Individual>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<LegalEntity>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<ExpenseType>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<CashRegister>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Contract>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Reservation>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Payment>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Expense>().HasQueryFilter(x => !x.IsDeleted);
        mb.Entity<Event>().HasQueryFilter(x => !x.IsDeleted);
    }
}
