using System.Text.Json;
using CertTool.Services.Acme;

namespace CertTool.Services.Porkbun;

/// <summary>Porkbun API key pair. Never logged: ToString hides the values.</summary>
public sealed record PorkbunCredentials(string ApiKey, string SecretApiKey)
{
    public override string ToString()
    {
        return "PorkbunCredentials { *** }";
    }
}

/// <summary>Keys typed in the "Enter new keys" pop-up, and whether to save them.</summary>
public sealed record PorkbunKeyEntry(PorkbunCredentials Credentials, bool Remember);

/// <summary>
///     Keeps the user's Porkbun API keys on this computer in one file, encrypted with the ACME account passphrase
///     (same AES-256-GCM envelope as the ACME account). Not tied to the Let's Encrypt contact email.
/// </summary>
public sealed class PorkbunCredentialStore
{
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CertTool");

    public string FilePath => Path.Combine(_directory, "porkbun-credentials.json");

    public bool Exists
    {
        get
        {
            RestoreFromPerEmailFile();
            return File.Exists(FilePath);
        }
    }

    // A short-lived build (2026-12-12) moved this file to porkbun-<hash>.json, keyed by email.
    // If that happened, move the newest such file back. Runs only when the main file is missing.
    private void RestoreFromPerEmailFile()
    {
        if (File.Exists(FilePath) || !Directory.Exists(_directory)) return;
        var newest = new DirectoryInfo(_directory).GetFiles("porkbun-*.json")
            .Where(f => f.Name != "porkbun-credentials.json" && f.Name.Length == "porkbun-.json".Length + 64)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .FirstOrDefault();
        if (newest is null) return;
        try
        {
            File.Move(newest.FullName, FilePath);
        }
        catch (IOException)
        {
        }
    }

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
                "Use the passphrase you saved them with, or click \"Enter new keys\".", ex);
        }

        var stored = JsonSerializer.Deserialize<StoredKeys>(plaintext);
        if (stored is null || string.IsNullOrWhiteSpace(stored.ApiKey) ||
            string.IsNullOrWhiteSpace(stored.SecretApiKey))
            throw new InvalidDataException("The saved Porkbun keys are damaged. Click \"Enter new keys\".");
        return new PorkbunCredentials(stored.ApiKey, stored.SecretApiKey);
    }

    public async Task SaveAsync(PorkbunCredentials credentials, string passphrase)
    {
        Directory.CreateDirectory(_directory);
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
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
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