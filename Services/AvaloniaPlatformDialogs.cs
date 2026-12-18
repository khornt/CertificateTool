using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using CertTool.Services.Porkbun;

namespace CertTool.Services;

public sealed class AvaloniaPlatformDialogs : IPlatformDialogs
{
    public Window? Owner { get; set; }

    public async Task<string?> SelectFolderAsync(string? previous = null)
    {
        var owner = Owner ?? throw new InvalidOperationException("Main window is not initialized.");
        IStorageFolder? start = null;
        if (!string.IsNullOrEmpty(previous))
            start = await owner.StorageProvider.TryGetFolderFromPathAsync(previous);
        var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select certificate output directory", AllowMultiple = false, SuggestedStartLocation = start
        });
        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }

    public async Task<string?> OpenFileAsync()
    {
        var owner = Owner ?? throw new InvalidOperationException("Main window is not initialized.");
        var results = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            { Title = "Open public key PEM", AllowMultiple = false });
        return results.Count == 0 ? null : results[0].TryGetLocalPath();
    }

    public async Task<string?> SaveFileAsync(string suggestedName)
    {
        var owner = Owner ?? throw new InvalidOperationException("Main window is not initialized.");
        var file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            { Title = "Save JWK", SuggestedFileName = suggestedName, DefaultExtension = "jwk" });
        return file?.TryGetLocalPath();
    }

    public async Task CopyAsync(string text)
    {
        if (Owner?.Clipboard is { } clipboard) await clipboard.SetTextAsync(text);
    }

    public async Task<bool> ConfirmAsync(string text)
    {
        return await ShowDialogAsync(text, true);
    }

    public void ShowMessage(string? text)
    {
        _ = ShowDialogAsync(text ?? "Unknown error", false);
    }

    public async Task<string?> AskAcmePassphraseAsync()
    {
        var owner = Owner ?? throw new InvalidOperationException("Main window is not initialized.");
        var dialog = new Window
        {
            Title = "Unlock / Protect ACME Account", Width = 440, SizeToContent = SizeToContent.Height,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var first = new TextBox { PasswordChar = '●' };
        var second = new TextBox { PasswordChar = '●' };
        var error = new TextBlock { Foreground = Brushes.IndianRed };
        var show = new CheckBox { Content = "Show passphrase" };
        show.IsCheckedChanged += (_, _) =>
        {
            var reveal = show.IsChecked == true;
            first.RevealPassword = reveal;
            second.RevealPassword = reveal;
        };
        var buttons = new StackPanel
            { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10 };
        var cancel = new Button { Content = "Cancel" };
        var ok = new Button { Content = "Continue" };
        cancel.Click += (_, _) => dialog.Close(null);
        ok.Click += (_, _) =>
        {
            if ((first.Text ?? "").Length < 12) error.Text = "Use a passphrase of at least 12 characters.";
            else if (first.Text != second.Text) error.Text = "Passphrases do not match.";
            else dialog.Close(first.Text);
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        dialog.Content = new StackPanel
        {
            Spacing = 9, Margin = new Thickness(20), Children =
            {
                new TextBlock
                {
                    Text =
                        "ACME account passphrase (separate from PFX password). Use the same passphrase to reuse the account.",
                    TextWrapping = TextWrapping.Wrap
                },
                new TextBlock { Text = "Passphrase" }, first, new TextBlock { Text = "Confirm passphrase" }, second,
                show, error, buttons
            }
        };
        return await dialog.ShowDialog<string?>(owner);
    }

    public async Task<PorkbunKeyEntry?> AskPorkbunKeysAsync()
    {
        var owner = Owner ?? throw new InvalidOperationException("Main window is not initialized.");
        var dialog = new Window
        {
            Title = "Porkbun API keys", Width = 460, SizeToContent = SizeToContent.Height,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var apiKey = new TextBox { PasswordChar = '\u25CF' };
        var secret = new TextBox { PasswordChar = '\u25CF' };
        var show = new CheckBox { Content = "Show keys" };
        show.IsCheckedChanged += (_, _) =>
        {
            apiKey.RevealPassword = show.IsChecked == true;
            secret.RevealPassword = show.IsChecked == true;
        };
        var remember = new CheckBox
        {
            Content = new TextBlock
            {
                Text = "Remember these keys on this computer (encrypted with your ACME passphrase)",
                TextWrapping = TextWrapping.Wrap
            },
            IsChecked = true
        };
        var error = new TextBlock { Foreground = Brushes.IndianRed, TextWrapping = TextWrapping.Wrap };
        var buttons = new StackPanel
            { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 10 };
        var cancel = new Button { Content = "Cancel" };
        var ok = new Button { Content = "Use these keys" };
        cancel.Click += (_, _) => dialog.Close(null);
        ok.Click += (_, _) =>
        {
            var key = (apiKey.Text ?? "").Trim();
            var sec = (secret.Text ?? "").Trim();
            if (key.Length == 0 || sec.Length == 0)
                error.Text = "Enter both the API key and the secret API key.";
            else
                dialog.Close(new PorkbunKeyEntry(new PorkbunCredentials(key, sec), remember.IsChecked == true));
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        dialog.Content = new StackPanel
        {
            Spacing = 9, Margin = new Thickness(20), Children =
            {
                new TextBlock
                {
                    Text =
                        "Find the keys on porkbun.com under Account > API Access. The domain must have API access turned on.",
                    TextWrapping = TextWrapping.Wrap
                },
                new TextBlock { Text = "API key" }, apiKey, new TextBlock { Text = "Secret API key" }, secret, show,
                remember, error, buttons
            }
        };
        return await dialog.ShowDialog<PorkbunKeyEntry?>(owner);
    }

    private async Task<bool> ShowDialogAsync(string text, bool confirm)
    {
        var owner = Owner ?? throw new InvalidOperationException("Main window is not initialized.");
        var dialog = new Window
        {
            Title = "CertTool", Width = 450, SizeToContent = SizeToContent.Height,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        var row = new StackPanel
            { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Right };
        var yes = new Button { Content = confirm ? "Yes" : "OK", MinWidth = 80 };
        yes.Click += (_, _) => dialog.Close(true);
        if (confirm)
        {
            var no = new Button { Content = "No", MinWidth = 80 };
            no.Click += (_, _) => dialog.Close(false);
            row.Children.Add(no);
        }

        row.Children.Add(yes);
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 16, Children =
                { new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, row }
        };
        return await dialog.ShowDialog<bool>(owner);
    }
}