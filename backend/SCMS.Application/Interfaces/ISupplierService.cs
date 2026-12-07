using SCMS.Application.DTOs;
using SCMS.Core.Entities;

namespace SCMS.Application.Interfaces;

public interface ISupplierService
{
    Task<IEnumerable<SupplierDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SupplierDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SupplierDto> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateSupplierRequest request, CancellationToken cancellationToken = default);
}