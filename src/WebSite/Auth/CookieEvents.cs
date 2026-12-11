using Microsoft.AspNetCore.Authentication.Cookies;

namespace VideoGallery.Website.Auth;

public class CookieEvents(IUserTokenStore store) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var token = await store.GetTokenAsync(context.Principal!, CancellationToken.None);
        if (token.IsError || token.Expiration <= DateTimeOffset.UtcNow)
        {
            context.RejectPrincipal();
        }

        await base.ValidatePrincipal(context);
    }
}