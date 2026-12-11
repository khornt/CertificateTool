using System.Text.Json;
using CertTool.Services.Acme;

namespace CertTool.Services.Porkbun;

/// <summary>Porkbun API key pair. Never logged: ToString hides the values.</summary>
public sealed record PorkbunCredentials(string ApiKey, string SecretApiKey)
{
    public override string ToString() => "PorkbunCredentials { *** }";
}

/// <summary>
/// Keeps the user's Porkbun API keys on this computer, encrypted with the ACME account passphrase
/// (same AES-256-GCM envelope as the ACME account). Stored next to the ACME accounts, outside the repo.
/// </summary>
public sealed class PorkbunCredentialStore
{
    public string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "CertTool", "porkbun-credentials.json");

    public bool Exists => File.Exists(FilePath);

    public async Task<PorkbunCredentials> LoadAsync(string passphrase)
    {
        var json = await File.ReadAllTextAsync(FilePath);
        string plaintext;
        try
        {
            plaintext = AccountKeyProtection.Decrypt(json, passphrase);
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException(
                "Could not unlock the saved Porkbun keys with this passphrase. " +
                "Use the passphrase you saved them with, or enter the keys again.", ex);
        }

        var stored = JsonSerializer.Deserialize<StoredKeys>(plaintext);
        if (stored is null || string.IsNullOrWhiteSpace(stored.ApiKey) || string.IsNullOrWhiteSpace(stored.SecretApiKey))
            throw new InvalidDataException("The saved Porkbun keys are damaged. Enter the keys again.");
        return new PorkbunCredentials(stored.ApiKey, stored.SecretApiKey);
    }

    public async Task SaveAsync(PorkbunCredentials credentials, string passphrase)
    {
        var directory = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(directory);
        var plaintext = JsonSerializer.Serialize(new StoredKeys
        {
            ApiKey = credentials.ApiKey,
            SecretApiKey = credentials.SecretApiKey
        });
        var temp = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temp, AccountKeyProtection.Encrypt(plaintext, passphrase));
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(temp, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            File.Move(temp, FilePath, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    private sealed class StoredKeys
    {
        public string ApiKey { get; set; } = "";
        public string SecretApiKey { get; set; } = "";
    }
}
