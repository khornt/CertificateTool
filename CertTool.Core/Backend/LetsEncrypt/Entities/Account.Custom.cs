using CertTool.Backend.LetsEncrypt.Cryptography;
using CertTool.Backend.LetsEncrypt.Jws;
using Newtonsoft.Json;

namespace CertTool.Backend.LetsEncrypt.Entities;

public partial class Account
{
    // Ctors

    public Account()
    {
        TermsOfServiceAgreed = true;
    }

    public Account(RsaKeyPair key)
        : this()
    {
        Key = key;
        Signer = new JwsSigner(Key);
    }

    public Account(RsaKeyPair key, string location)
        : this(key)
    {
        Location = new Uri(location);
    }

    [JsonIgnore] public RsaKeyPair Key { get; } = null!;

    [JsonIgnore] public JwsSigner Signer { get; private set; } = null!;

    // Public Methods

    public void FillBy(Account account)
    {
        UnknownContent = account.UnknownContent;
        Location = account.Location;
        Error = account.Error;
        Status = account.Status;
        Contact = account.Contact;
        TermsOfServiceAgreed = account.TermsOfServiceAgreed;
        InitialIp = account.InitialIp;
        CreatedAt = account.CreatedAt;
    }

    // Static Methods

    public static Account Create(List<string> contactEmails)
    {
        var key = RsaKeyPair.New();

        return new Account(key)
        {
            Contact = contactEmails
        };
    }
}