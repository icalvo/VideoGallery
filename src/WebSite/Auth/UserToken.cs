namespace VideoGallery.Website.Auth;

public class UserToken
{
    /// <summary>
    /// The access token
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// The access token type
    /// </summary>
    public string? AccessTokenType { get; set; }

    /// <summary>
    /// The string representation of the JSON web key to use for DPoP.
    /// </summary>
    public string? DPoPJsonWebKey { get; set; }

    /// <summary>
    /// The access token expiration
    /// </summary>
    public DateTimeOffset Expiration { get; set; }

    /// <summary>
    /// The scope of the access tokens
    /// </summary>
    public string? Scope { get; set; }

    /// <summary>
    /// Error (if any) during token request
    /// </summary>
    public string? Error { get; set; }

    /// <summary>
    /// Checks for an error
    /// </summary>
    public bool IsError => !string.IsNullOrWhiteSpace(Error);

    /// <summary>
    /// The refresh token
    /// </summary>
    public string? RefreshToken { get; set; }
}
