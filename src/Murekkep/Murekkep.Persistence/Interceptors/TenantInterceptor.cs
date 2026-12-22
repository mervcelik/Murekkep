using Core.CrossCuttingConcerns.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Murekkep.Application.Services.Abstractions;
using Murekkep.Domain.Common;

namespace Murekkep.Persistence.Interceptors;

/// <summary>
/// Kiracı güvenliği (02-MIMARI.md §4): yeni kayıtlarda <c>CompanyId</c> token'daki şirketten atanır
/// (istemciden gelen değer yok sayılır); mevcut kaydın <c>CompanyId</c>'si değiştirilemez.
/// Kullanıcısız bağlamda (arka plan işi) kiracı kodla verilmiş olmalıdır.
/// </summary>
public sealed class TenantInterceptor(ICurrentUser currentUser) : SaveChangesInterceptor
{
    public const string TenantRequiredErrorCode = "TENANT_REQUIRED";
    public const string TenantChangeErrorCode = "TENANT_CHANGE_FORBIDDEN";

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null) return;

        foreach (var entry in context.ChangeTracker.Entries<ITenantEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (currentUser.CompanyId is { } companyId)
                        entry.Entity.CompanyId = companyId;
                    else if (currentUser.IsAuthenticated || entry.Entity.CompanyId == Guid.Empty)
                        throw new AuthorizationException("Bu kayıt sadece bir şirket adına oluşturulabilir.", TenantRequiredErrorCode);
                    break;

                case EntityState.Modified:
                    var property = entry.Property(e => e.CompanyId);
                    if (property.IsModified && !Equals(property.OriginalValue, property.CurrentValue))
                        throw new AuthorizationException("Kaydın şirketi değiştirilemez.", TenantChangeErrorCode);
                    break;
            }
        }
    }
}
