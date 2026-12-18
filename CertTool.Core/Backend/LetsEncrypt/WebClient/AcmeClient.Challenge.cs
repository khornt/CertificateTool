using System.Text;
using CertTool.Backend.LetsEncrypt.Entities;
using CertTool.Backend.LetsEncrypt.Jws;
using LetsEncrypt.Client.Cryptography;
using Newtonsoft.Json;

namespace CertTool.Backend.LetsEncrypt.WebClient;

public partial class AcmeClient
{
    public async Task<List<Challenge>> GetDnsChallenges(Account account, Order order)
    {
        var result = new List<Challenge>();
        foreach (var authorizationLocation in order.Authorizations)
        {
            var authorization = await GetAuthorizationAsync(account, authorizationLocation);
            var challenges = authorization.Challenges.Where(i => i.Type == ChallengeType.Dns01).ToList();

            foreach (var challenge in challenges)
            {
                challenge.DnsKey = "_acme-challenge." + authorization.Identifier.Value.Replace("*.", string.Empty);
                challenge.VerificationKey = GetChallengeKey(account, challenge.Token);
                challenge.VerificationValue = GetChallengeDnsText(account, challenge.Token);
            }

            result.AddRange(challenges);
        }

        return result;
    }

    public async Task<Challenge> GetChallengeAsync(Account account, Challenge challenge)
    {
        var nonce = await GetNonceAsync();

        var signedData = account.Signer.Sign(null, account.Location, challenge.Url, nonce);
        return await PostAsync<Challenge>(challenge.Url, signedData);
    }

    public async Task ValidateChallengeAsync(Account account, Challenge challenge)
    {
        var nonce = await GetNonceAsync();

        var signedData = account.Signer.Sign(new { }, account.Location, challenge.Url, nonce);
        await PostAsync<Challenge>(challenge.Url, signedData);
    }

    // Private Methods

    private async Task<Authorization> GetAuthorizationAsync(Account account, Uri authorizationId)
    {
        var nonce = await GetNonceAsync();

        var signedData = account.Signer.Sign(null, account.Location, authorizationId, nonce);
        return await PostAsync<Authorization>(authorizationId, signedData);
    }

    //

    //private async Task<Authorization> DeactivateChallengeAsync(Uri location)
    //{
    //    var auth = new Authorization { Status = AuthorizationStatus.Deactivated };
    //    var signedData = _jws.Sign(auth, location, location, Nonce);
    //    return await PostAsync<Authorization>(location, signedData);
    //}

    private string GetChallengeKey(Account account, string token)
    {
        var jwkJson = JsonConvert.SerializeObject(account.Key.Jwk, Formatting.None, _jsonSettings);
        var jwkBytes = Encoding.UTF8.GetBytes(jwkJson);
        var jwkThumbprint = Sha256HashProvider.ComputeHash(jwkBytes);
        var jwkThumbprintEncoded = JwsConvert.ToBase64String(jwkThumbprint);
        return $"{token}.{jwkThumbprintEncoded}";
    }

    private string GetChallengeDnsText(Account account, string token)
    {
        var key = GetChallengeKey(account, token);
        var hashed = Sha256HashProvider.ComputeHash(Encoding.UTF8.GetBytes(key));
        return JwsConvert.ToBase64String(hashed);
    }
}