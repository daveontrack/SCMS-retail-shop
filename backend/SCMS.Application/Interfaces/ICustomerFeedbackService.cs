using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.Application.Interfaces;

public interface ICustomerFeedbackService
{
    Task<IEnumerable<CustomerFeedbackDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<CustomerFeedbackDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerFeedbackDto> CreateAsync(CreateCustomerFeedbackRequest request, CancellationToken cancellationToken = default);

    Task<IEnumerable<CustomerFeedbackDto>> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<IEnumerable<CustomerFeedbackDto>> GetByRatingAsync(int? rating, CancellationToken cancellationToken = default);
}