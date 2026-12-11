using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Primitives;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace VideoGallery.Website.Auth;

public static class AuthStartup
{
    public static void RegisterServices(WebApplicationBuilder builder, IConfiguration config)
    {
        var sc = builder.Services;
        sc.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                options.DefaultSignOutScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.EventsType = typeof(CookieEvents);
            })
            .AddOpenIdConnect(options =>
            {
                var oidcConfig = config.GetSection("OpenIDConnectSettings");

                options.Authority = oidcConfig["Authority"];
                options.ClientId = oidcConfig["ClientId"];
                options.ResponseType = OpenIdConnectResponseType.Code;

                options.MapInboundClaims = false;
                options.GetClaimsFromUserInfoEndpoint = true;
                options.SaveTokens = false;

                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("email");
                options.Scope.Add("profile");
                options.Scope.Add("files.metadata.read");
                options.Scope.Add("files.content.read");
                options.Scope.Add("files.content.write");
                options.Scope.Add("sharing.read");
                options.Scope.Add("sharing.write");

                options.TokenValidationParameters.NameClaimType = JwtRegisteredClaimNames.Name;
                options.TokenValidationParameters.RoleClaimType = "roles";

                options.ProtocolValidator.RequireNonce = false;
                options.EventsType = typeof(OidcEvents);
            });

        var requireAuthPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(requireAuthPolicy);
        sc.AddMemoryCache();
        sc.AddTransient<IUserTokenStore, ServerSideTokenStore>();
        sc.AddDistributedMemoryCache();
        // register events to customize authentication handlers
        sc.AddTransient<CookieEvents>();
        sc.AddTransient<OidcEvents>();
    }

    public static void ConfigurePipeline(WebApplication app)
    {
        // Cookie policy must run before anything that reads/writes auth cookies (OIDC correlation/nonce).
        app.UseCookiePolicy(new CookiePolicyOptions
        {
            MinimumSameSitePolicy = SameSiteMode.Unspecified,
        });
        app.UseAuthentication();
        app.UseAuthorization();
    }

    public static void MapEndpoints(WebApplication app)
    {
        app.MapGet(
                "/account/login",
                (string? returnUrl, HttpContext ctx) =>
                {
                    StringValues url = ctx.Request.Query["url"];

                    string redirectUri = "/";

                    if (!string.IsNullOrWhiteSpace(returnUrl))
                    {
                        if (MyUrlHelper.IsLocalUrl(url))
                        {
                            redirectUri = returnUrl;
                        }
                    }

                    var props = new AuthenticationProperties
                    {
                        RedirectUri = redirectUri
                    };

                    return Results.Challenge(props);
                })
            .AllowAnonymous();

        app.MapGet(
                "/accounts/logout",
                () => Results.SignOut(null, [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]))
            .AllowAnonymous();
    }
}
