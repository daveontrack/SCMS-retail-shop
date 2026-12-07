using SCMS.Application.DTOs;
using SCMS.Core.Entities;

namespace SCMS.Application.Interfaces;

public interface ICategoryService
{
    Task<IEnumerable<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CategoryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateCategoryRequest request, CancellationToken cancellationToken = default);
}