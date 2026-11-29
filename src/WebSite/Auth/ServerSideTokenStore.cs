using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;

namespace VideoGallery.Website.Auth;

public class ServerSideTokenStore(IMemoryCache memoryCache) : IUserTokenStore
{
    public Task<UserToken> GetTokenAsync(ClaimsPrincipal user, CancellationToken ct)
    {
        var sub = user.FindFirst("sub")?.Value ?? throw new InvalidOperationException("no sub claim");

        return Task.FromResult(memoryCache.Get<UserToken>(sub) ?? new UserToken { Error = "not found" });
    }
    
    public Task StoreTokenAsync(ClaimsPrincipal user, UserToken token)
    {
        var sub = user.FindFirst("sub")?.Value ?? throw new InvalidOperationException("no sub claim");
        memoryCache.Set(sub, token);
        
        return Task.CompletedTask;
    }
    
    public Task ClearTokenAsync(ClaimsPrincipal user)
    {
        var sub = user.FindFirst("sub")?.Value ?? throw new InvalidOperationException("no sub claim");
        
        memoryCache.Remove(sub);
        return Task.CompletedTask;
    }
}