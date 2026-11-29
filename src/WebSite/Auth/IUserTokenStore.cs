using System.Security.Claims;

namespace VideoGallery.Website.Auth;

public interface IUserTokenStore
{
    /// <summary>
    /// Stores tokens
    /// </summary>
    /// <param name="user">User the tokens belong to</param>
    /// <param name="token"></param>
    /// <returns></returns>
    Task StoreTokenAsync(ClaimsPrincipal user, UserToken token);

    /// <summary>
    /// Retrieves tokens from store
    /// </summary>
    /// <param name="user">User the tokens belong to</param>
    /// <param name="ct"></param>
    /// <returns>access and refresh token and access token expiration</returns>
    Task<UserToken> GetTokenAsync(ClaimsPrincipal user, CancellationToken ct);

    /// <summary>
    /// Clears the stored tokens for a given user
    /// </summary>
    /// <param name="user">User the tokens belong to</param>
    /// <returns></returns>
    Task ClearTokenAsync(ClaimsPrincipal user);
}
