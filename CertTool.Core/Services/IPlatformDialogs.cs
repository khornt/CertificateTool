using CertTool.Services.Porkbun;

namespace CertTool.Services;

/// <summary>
///     UI-agnostic abstraction for dialogs, file pickers and clipboard access.
///     Implemented by the UI host.
/// </summary>
public interface IPlatformDialogs
{
    Task<string?> SelectFolderAsync(string? previous = null);
    Task<string?> OpenFileAsync();
    Task<string?> SaveFileAsync(string suggestedName);
    Task CopyAsync(string text);
    Task<bool> ConfirmAsync(string text);
    void ShowMessage(string? text);
    Task<string?> AskAcmePassphraseAsync();

    /// <summary>Asks for the Porkbun API key pair. Null when cancelled.</summary>
    Task<PorkbunKeyEntry?> AskPorkbunKeysAsync();
}