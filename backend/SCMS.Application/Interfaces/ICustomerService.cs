using SCMS.Application.DTOs;
using SCMS.Core.Entities;

namespace SCMS.Application.Interfaces;

public interface ICustomerService
{
    Task<IEnumerable<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<IEnumerable<FollowUpDto>> GetFollowUpsAsync(Guid id, CancellationToken cancellationToken = default);
}