namespace SCMS.Application.Interfaces;

public interface IRoleInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
