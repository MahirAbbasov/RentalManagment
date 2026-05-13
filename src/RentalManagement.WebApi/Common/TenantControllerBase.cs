using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentalManagement.Application.Dtos;
using RentalManagement.Application.Interfaces;
using RentalManagement.Domain.Entities;
using RentalManagement.Infrastructure.Persistence;
using System.Text.Json;

namespace RentalManagement.WebApi.Common;

/// <summary>
/// Tenant-scoped base controller. Provides helpers for:
///   - resolving current company id (admin or user with x-company-id header)
///   - writing audit logs
///   - applying soft delete consistently
/// </summary>
[Authorize]
[ApiController]
public abstract class TenantControllerBase : ControllerBase
{
    protected readonly AppDbContext Db;
    protected readonly ICurrentUser Current;

    protected TenantControllerBase(AppDbContext db, ICurrentUser current)
    { Db = db; Current = current; }

    /// <summary>
    /// Resolves the CompanyId for the current request. Admins may pass any
    /// company id (x-company-id header). Regular users must have access to it.
    /// </summary>
    protected async Task<Guid> RequireCompanyAsync()
    {
        if (Current.UserId == null) throw new UnauthorizedAccessException("Not authenticated");

        var requested = Current.CompanyId;

        if (Current.Role == "admin")
        {
            if (requested != null) return requested.Value;
            throw new InvalidOperationException("Admin must provide x-company-id header");
        }

        var allowed = await Db.UserCompanyAccesses
            .Where(x => x.UserId == Current.UserId)
            .Select(x => x.CompanyId)
            .ToListAsync();

        if (allowed.Count == 0)
            throw new InvalidOperationException("User has no company assigned");

        if (requested != null && allowed.Contains(requested.Value))
            return requested.Value;

        // Fallback to first allowed company when header missing
        return allowed[0];
    }

    protected async Task AuditAsync(string action, string entity, Guid? entityId, object? extra = null)
    {
        Db.AuditLogs.Add(new AuditLog
        {
            UserId = Current.UserId,
            Username = Current.Username,
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Ip = Current.Ip,
            ExtraJson = extra == null ? "{}" : JsonSerializer.Serialize(extra),
        });
        await Db.SaveChangesAsync();
    }
}
