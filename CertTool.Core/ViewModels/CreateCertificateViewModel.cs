using System.Net.Mail;
using System.Windows.Input;
using CertTool.Commands;
using CertTool.Services;
using CertTool.Services.Acme;
using CertTool.Services.Porkbun;

namespace CertTool.ViewModels;

public class CreateCertificateViewModel : ViewModelBase
{
    private readonly IAcmeService _acmeService;
    private readonly IPlatformDialogs _dialogs;
    private readonly DnsPropagationService _dns;
    private readonly CertificateExportService _export;
    private readonly PorkbunDnsService _porkbun;
    private readonly PorkbunCredentialStore _porkbunKeys;
    private string _challengeText = "";
    private string _confirmPfxPassword = "";
    private string _email = "";

    private string _fqdn = "";

    // Keys from the "Enter new keys" pop-up, kept in memory for this page only.
    private PorkbunKeyEntry? _newKeys;
    private string _pfxPassword = "";
    private int _state;

    public CreateCertificateViewModel(IAcmeService acmeService, PorkbunDnsService porkbun,
        DnsPropagationService dns, CertificateExportService export, IPlatformDialogs dialogs,
        PorkbunCredentialStore porkbunKeys)
    {
        _dialogs = dialogs;
        _porkbunKeys = porkbunKeys;
        _acmeService = acmeService;
        _porkbun = porkbun;
        _dns = dns;
        _export = export;
        CreateCertificateCommand = new TaskDelegateCommand(ExecuteCreateCertificate, () => State == 0 && PasswordsMatch)
            .ObservesProperty(() => State)
            .ObservesProperty(() => PasswordsMatch);
        ForgetPorkbunKeysCommand =
            new TaskDelegateCommand(ExecuteForgetPorkbunKeys, () => State == 0 && HasSavedPorkbunKeys)
                .ObservesProperty(() => State)
                .ObservesProperty(() => HasSavedPorkbunKeys);
        EnterPorkbunKeysCommand = new TaskDelegateCommand(ExecuteEnterPorkbunKeys, () => State == 0)
            .ObservesProperty(() => State);
    }

    // Rough shape check (name@domain.tld) so the status line only looks up real-looking addresses.
    private bool HasEmail
    {
        get
        {
            var email = Email.Trim();
            var at = email.IndexOf('@');
            return at > 0 && at == email.LastIndexOf('@') && email.IndexOf('.', at) > at + 1 &&
                   !email.EndsWith('.') && !email.Any(char.IsWhiteSpace) &&
                   MailAddress.TryCreate(email, out _);
        }
    }

    /// <summary>True when Porkbun keys are saved on this computer. Independent of the contact email.</summary>
    public bool HasSavedPorkbunKeys => _porkbunKeys.Exists;

    /// <summary>One line telling the user which Porkbun keys will be used.</summary>
    public string PorkbunKeyStatus
    {
        get
        {
            if (_newKeys is not null)
                return _newKeys.Remember
                    ? "New keys entered. They will be saved on this computer once Porkbun accepts them."
                    : "New keys entered for this session only (not saved).";
            return HasSavedPorkbunKeys
                ? "\u2713 Saved Porkbun keys found on this computer. They unlock with your ACME passphrase."
                : "No Porkbun keys saved on this computer. You will be asked for them when you create the certificate.";
        }
    }

    public ICommand ForgetPorkbunKeysCommand { get; }
    public ICommand EnterPorkbunKeysCommand { get; }

    // Transient UI inputs only: never serialized or written to application settings.
    public string PfxPassword
    {
        get => _pfxPassword;
        set
        {
            _pfxPassword = value ?? "";
            OnPropertyChanged();
            OnPropertyChanged(nameof(PasswordsMatch));
        }
    }

    public string ConfirmPfxPassword
    {
        get => _confirmPfxPassword;
        set
        {
            _confirmPfxPassword = value ?? "";
            OnPropertyChanged();
            OnPropertyChanged(nameof(PasswordsMatch));
        }
    }

    public bool PasswordsMatch =>
        !string.IsNullOrWhiteSpace(PfxPassword) &&
        string.Equals(PfxPassword, ConfirmPfxPassword, StringComparison.Ordinal);

    public ICommand CreateCertificateCommand { get; }

    public string FQDN
    {
        get => _fqdn;
        set
        {
            _fqdn = value;
            OnPropertyChanged();
        }
    }

    public string Email
    {
        get => _email;
        set
        {
            _email = value ?? "";
            OnPropertyChanged();
        }
    }

    public int State
    {
        get => _state;
        set
        {
            _state = value;
            OnPropertyChanged();
        }
    }

    public string ChallengeText
    {
        get => _challengeText;
        set
        {
            _challengeText = value;
            OnPropertyChanged();
        }
    }

    private void RaiseKeyStatus()
    {
        OnPropertyChanged(nameof(HasSavedPorkbunKeys));
        OnPropertyChanged(nameof(PorkbunKeyStatus));
    }

    private async Task ExecuteEnterPorkbunKeys()
    {
        var entry = await _dialogs.AskPorkbunKeysAsync();
        if (entry is null) return;
        _newKeys = entry;
        RaiseKeyStatus();
    }

    private async Task ExecuteForgetPorkbunKeys()
    {
        if (!await _dialogs.ConfirmAsync("Delete the Porkbun keys saved on this computer?")) return;
        _porkbunKeys.Delete();
        RaiseKeyStatus();
        Report("Saved Porkbun keys deleted from this computer.");
    }

    private void Report(string message)
    {
        ChallengeText += $"{DateTime.Now:HH:mm:ss}  {message}\n";
    }

    private async Task ExecuteCreateCertificate()
    {
        State = 1;
        ChallengeText = "";
        var records = new List<CreatedDnsRecord>();
        PorkbunCredentials? porkbunKeys = null;
        try
        {
            var fqdn = FQDN.Trim().TrimEnd('.').ToLowerInvariant();
            if (!HasEmail) throw new ArgumentException("Enter a valid ACME contact email.");
            if (!PasswordsMatch) throw new InvalidOperationException("Enter matching, non-empty PFX passwords.");
            var exportPassword = PfxPassword;
            var email = Email.Trim();

            // No keys entered and none saved: ask for them now.
            if (_newKeys is null && !HasSavedPorkbunKeys)
            {
                _newKeys = await _dialogs.AskPorkbunKeysAsync();
                RaiseKeyStatus();
                if (_newKeys is null)
                {
                    Report("Certificate creation cancelled: Porkbun API keys not entered.");
                    return;
                }
            }

            // Ask before any ACME order or DNS record is created.
            var destination = await _export.ChooseDestinationAsync(fqdn);
            if (destination is null)
            {
                Report("Certificate creation cancelled: no export folder selected or overwrite declined.");
                return;
            }

            // Passphrase is distinct from the certificate's PFX export password.
            var accountPassphrase = await _dialogs.AskAcmePassphraseAsync();
            if (accountPassphrase is null)
            {
                Report("Certificate creation cancelled: ACME account passphrase not entered.");
                return;
            }

            // Newly entered keys win over saved ones. Saved keys are unlocked with the ACME passphrase.
            var newKeys = _newKeys;
            if (newKeys is null) Report("Unlocking saved Porkbun keys...");
            porkbunKeys = newKeys?.Credentials ?? await _porkbunKeys.LoadAsync(accountPassphrase);
            RaiseKeyStatus();
            Report("Checking Porkbun API keys...");
            await _porkbun.PingAsync(porkbunKeys);
            if (newKeys is { Remember: true })
            {
                await _porkbunKeys.SaveAsync(porkbunKeys, accountPassphrase);
                _newKeys = null;
                RaiseKeyStatus();
                Report("Porkbun keys saved on this computer, encrypted with your ACME passphrase.");
            }

            Report("Creating Let's Encrypt ACME order...");
            var store = await _acmeService.CreateChallengeAsync(fqdn, email, accountPassphrase);
            if (store.Challenges.Count == 0) throw new InvalidOperationException("No DNS-01 challenges returned.");
            foreach (var challenge in store.Challenges)
            {
                Report($"Creating Porkbun TXT record: {challenge.DnsKey}");
                var record = await _porkbun.CreateTxtAsync(porkbunKeys, challenge.DnsKey, challenge.VerificationValue);
                records.Add(record);
            }

            foreach (var challenge in store.Challenges)
            {
                Report($"Checking DNS propagation: {challenge.DnsKey}");
                await _dns.WaitForTxtAsync(challenge.DnsKey, challenge.VerificationValue, Report);
            }

            Report("Requesting ACME challenge validation...");
            await _acmeService.ValidateChallengeAsync(store);
            Report("Finalizing order and retrieving certificate...");
            if (store.Account is null || store.Order is null)
                throw new InvalidOperationException("ACME account or order is missing.");
            var certificate = await _acmeService.GenerateCertificateAsync(store.Account, store.Order, fqdn);

            Report($"Saving certificate files to: {destination.Directory}");
            await _export.ExportAsync(destination, certificate, exportPassword);
            Report("Certificate generated and saved successfully.");
        }
        catch (Exception ex)
        {
            Report("FAILED: " + ex.Message);
        }
        finally
        {
            // Cleanup failure is reported, never hidden. Limit deletion to IDs created during this run.
            foreach (var record in records)
                try
                {
                    await _porkbun.DeleteAsync(porkbunKeys!, record);
                    Report($"Deleted temporary DNS record {record.Id}.");
                }
                catch (Exception ex)
                {
                    Report($"WARNING: Remove temporary Porkbun TXT record ID {record.Id} manually: {ex.Message}");
                }

            State = 0;
        }
    }
}