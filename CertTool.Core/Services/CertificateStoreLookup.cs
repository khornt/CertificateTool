using System.Security.Cryptography.X509Certificates;

namespace CertTool.Services;

/// <summary>
///     Finds certificates by thumbprint in the OS certificate store.
///     Windows: LocalMachine/My first, then CurrentUser/My.
///     Linux and macOS: only CurrentUser/My, because .NET only opens the Root and
///     CertificateAuthority stores under LocalMachine there.
/// </summary>
public static class CertificateStoreLookup
{
    private static readonly (StoreLocation Location, StoreName Name)[] Stores =
        OperatingSystem.IsWindows()
            ? [(StoreLocation.LocalMachine, StoreName.My), (StoreLocation.CurrentUser, StoreName.My)]
            : [(StoreLocation.CurrentUser, StoreName.My)];

    /// <summary>The stores searched on this OS, for messages, e.g. "LocalMachine/My, CurrentUser/My".</summary>
    public static string SearchedStores =>
        string.Join(", ", Stores.Select(s => $"{s.Location}/{s.Name}"));

    public static X509Certificate2? FindByThumbprint(string thumbprint)
    {
        var wanted = Normalize(thumbprint);
        if (wanted.Length == 0) return null;

        foreach (var (location, name) in Stores)
        {
            using var store = new X509Store(name, location);
            store.Open(OpenFlags.ReadOnly);
            var match = store.Certificates
                .FirstOrDefault(c =>
                    string.Equals(Normalize(c.Thumbprint), wanted, StringComparison.OrdinalIgnoreCase));
            if (match is not null) return match;
        }

        return null;
    }

    // Thumbprints copied from Windows certificate dialogs often contain spaces
    // and an invisible left-to-right mark (U+200E).
    private static string Normalize(string? thumbprint)
    {
        return new string((thumbprint ?? "").Where(ch => !char.IsWhiteSpace(ch) && ch != '‎').ToArray());
    }
}