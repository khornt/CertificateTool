using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CertTool.Services;
using Microsoft.IdentityModel.Tokens;


namespace CertTool.Backend.OAuthTest;

public class TokenService
{
    private static readonly Lazy<HttpClient> HttpClient = new(() => new HttpClient());
    
    public async Task<string?> GetToken(string tokenEndpoint, string clientId, string certificateThumbprint, string kid)
    {
        if (string.IsNullOrWhiteSpace(tokenEndpoint) ||
            !Uri.TryCreate(tokenEndpoint, UriKind.Absolute, out var endpointUri) ||
            endpointUri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("Enter a valid HTTPS token endpoint.", nameof(tokenEndpoint));
        if (string.IsNullOrWhiteSpace(clientId))
            throw new ArgumentException("Client ID must not be empty.", nameof(clientId));
        if (string.IsNullOrWhiteSpace(certificateThumbprint))
            throw new ArgumentException("Certificate thumbprint must not be empty.", nameof(certificateThumbprint));

        var credentials = GetSigningCredentials(certificateThumbprint);
        var now = DateTimeOffset.UtcNow;

        var jwt = new JwtSecurityToken(
            clientId,
            tokenEndpoint,
            new[]
            {
                new Claim("sub", clientId),
                new Claim("jti", Guid.NewGuid().ToString())
            },
            now.UtcDateTime,
            now.AddMinutes(5).UtcDateTime,
            credentials
        );

        // KID is independent of the certificate thumbprint and has no default.
        // A blank KID means no kid header is sent.
        jwt.Header.Remove("kid");
        if (!string.IsNullOrWhiteSpace(kid))
            jwt.Header["kid"] = kid;
        jwt.Header.Remove("x5t");

        var handler = new JwtSecurityTokenHandler();

        string clientAssertion;
        try
        {
            clientAssertion = handler.WriteToken(jwt);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating JWT: {ex.Message}");
            return null;
        }


        var payload = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
            ["client_assertion"] = clientAssertion
        });

        using var response = await HttpClient.Value.PostAsync(tokenEndpoint, payload);
        var responseContent = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode) return responseContent;

        Console.WriteLine($"Error: {response.StatusCode}");
        Console.WriteLine(responseContent);

        return null;
    }

    private static X509SigningCredentials GetSigningCredentials(string certificateThumbprint)
    {
        // The thumbprint comes from the OAuth Token page, never from the environment.
        var signingCert = CertificateStoreLookup.FindByThumbprint(certificateThumbprint);

        if (signingCert is null)
            throw new InvalidOperationException(
                $"Signing certificate {certificateThumbprint} not found in {CertificateStoreLookup.SearchedStores}.");
        if (!signingCert.HasPrivateKey)
            throw new InvalidOperationException("Signing certificate has no private key.");

        return new X509SigningCredentials(signingCert, SecurityAlgorithms.RsaSha256);
    }
}
