using SCMS.Core.Entities;

namespace SCMS.Application.Interfaces;

/// <summary>
/// Provides access to the authenticated user's identity from the JWT claims.
/// This abstraction is populated by the authentication middleware before any
/// sales operation service call. It must never return Guid.Empty for normal
/// authenticated operations, and must never trust client-supplied employee IDs.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Gets the authenticated user's UserId from JWT ClaimsTypes.NameIdentifier or "sub" claim.
    /// Returns Guid.Empty if the user is not authenticated or the ID cannot be resolved.
    /// </summary>
    Guid UserId { get; }

    /// <summary>
    /// Gets the authenticated user's role from JWT RoleClaim.
    /// Returns empty string if no role claim is found.
    /// </summary>
    string Role { get; }

    /// <summary>
    /// Checks whether the current user is authenticated.
    /// </summary>
    bool IsAuthenticated { get; }
}