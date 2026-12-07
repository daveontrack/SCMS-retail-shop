using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.Application.Interfaces;

public interface IFollowUpService
{
    Task<IEnumerable<FollowUpDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<FollowUpDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<FollowUpDto> CreateAsync(CreateFollowUpRequest request, CancellationToken cancellationToken = default);

    Task<FollowUpDto> UpdateAsync(Guid id, CreateFollowUpRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IEnumerable<FollowUpDto>> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<IEnumerable<FollowUpDto>> GetByStatusAsync(string status, CancellationToken cancellationToken = default);

    Task<IEnumerable<FollowUpDto>> GetByAssignedToAsync(Guid? userId, CancellationToken cancellationToken = default);

    Task<IEnumerable<FollowUpDto>> GetByDueDateAsync(DateTime? dueBefore, CancellationToken cancellationToken = default);
}