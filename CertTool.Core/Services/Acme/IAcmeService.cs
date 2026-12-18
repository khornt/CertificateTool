using CertTool.Backend.LetsEncrypt.Entities;
using CertTool.Models.Dto;

namespace CertTool.Services.Acme;

public interface IAcmeService
{
    Task<ChallengeStore> CreateChallengeAsync(string fqdn, string email, string accountPassphrase);

    Task<bool> ValidateChallengeAsync(ChallengeStore challengeStore);

    Task<Certificate> GenerateCertificateAsync(Account account, Order order, string certificateCommonName);
}