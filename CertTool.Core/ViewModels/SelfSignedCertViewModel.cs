using System.Collections.ObjectModel;
using System.Windows.Input;
using CertTool.Commands;
using CertTool.Services;

namespace CertTool.ViewModels;

public class SelfSignedCertViewModel : ViewModelBase
{
    /// <summary>Largest validity accepted from the UI (about 100 years).</summary>
    private const int MaxValidDays = 36500;

    private readonly IPlatformDialogs _dialogs;
    private readonly INavigationService _navigationService;
    private string _certPwd = string.Empty;

    private string _commonName = string.Empty;
    private string _country = string.Empty;
    private string _localilty = string.Empty;
    private string _org = string.Empty;
    private string _orgUnit = string.Empty;
    private string _rootPwd = string.Empty;

    private CertificateGenerator.KeyAlgorithm _selectedAlgorithm = CertificateGenerator.KeyAlgorithm.Rsa;

    private int _selectedKeySize = 2048;

    private string _selectedSignatureHash = "SHA256";

    private bool _selfSigned;
    private string _state = string.Empty;

    private string _subjectAltNames = string.Empty;

    private string _validDays = "2825";

    public SelfSignedCertViewModel(NavigationService<SelfSignedCertViewModel> navigationService,
        IPlatformDialogs dialogs)
    {
        _navigationService = navigationService;
        _dialogs = dialogs;
        SelfSignedCertCommand = new TaskDelegateCommand(ExecuteCreateSertificateCommand, CanExecute);
    }

    public ICommand SelfSignedCertCommand { get; private set; }

    public Array Algorithms { get; } = Enum.GetValues(typeof(CertificateGenerator.KeyAlgorithm));
    public string[] SignatureHashes { get; } = ["SHA256", "SHA384", "SHA512"];
    public ObservableCollection<int> KeySizes { get; } = [2048, 3072, 4096];

    public CertificateGenerator.KeyAlgorithm SelectedAlgorithm
    {
        get => _selectedAlgorithm;
        set
        {
            if (_selectedAlgorithm == value) return;
            _selectedAlgorithm = value;
            OnPropertyChanged();
            KeySizes.Clear();
            foreach (var size in CertificateGenerator.AllowedKeySizes(value))
                KeySizes.Add(size);
            SelectedKeySize = KeySizes[0];
            SelectedSignatureHash = "SHA256";
        }
    }

    public int SelectedKeySize
    {
        get => _selectedKeySize;
        set
        {
            _selectedKeySize = value;
            OnPropertyChanged();
        }
    }

    public string SelectedSignatureHash
    {
        get => _selectedSignatureHash;
        set
        {
            _selectedSignatureHash = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     True: the server certificate signs itself, no root CA is created. Requires RSA.
    /// </summary>
    public bool SelfSigned
    {
        get => _selfSigned;
        set
        {
            if (_selfSigned == value) return;
            _selfSigned = value;
            if (value)
                SelectedAlgorithm = CertificateGenerator.KeyAlgorithm.Rsa;
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Comma separated DNS names and IP addresses for the SAN extension. The common name is always included.
    /// </summary>
    public string SubjectAltNames
    {
        get => _subjectAltNames;
        set
        {
            _subjectAltNames = value;
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Validity in days, as typed. Used for both the root CA and the server certificate.
    /// </summary>
    public string ValidDays
    {
        get => _validDays;
        set
        {
            _validDays = value;
            OnPropertyChanged();
        }
    }

    public string RootPwd
    {
        get => _rootPwd;
        set
        {
            _rootPwd = value;
            OnPropertyChanged();
        }
    }

    public string CertPwd
    {
        get => _certPwd;
        set
        {
            _certPwd = value;
            OnPropertyChanged();
        }
    }

    public string CommonName
    {
        get => _commonName;
        set
        {
            _commonName = value;
            OnPropertyChanged();
        }
    }

    public string OrgUnit
    {
        get => _orgUnit;
        set
        {
            _orgUnit = value;
            OnPropertyChanged();
        }
    }

    public string Org
    {
        get => _org;
        set
        {
            _org = value;
            OnPropertyChanged();
        }
    }

    public string Localilty
    {
        get => _localilty;
        set
        {
            _localilty = value;
            OnPropertyChanged();
        }
    }

    public string State
    {
        get => _state;
        set
        {
            _state = value;
            OnPropertyChanged();
        }
    }

    public string Country
    {
        get => _country;
        set
        {
            _country = value;
            OnPropertyChanged();
        }
    }

    private async Task ExecuteCreateSertificateCommand()
    {
        if (!int.TryParse(ValidDays.Trim(), out var validDays) ||
            validDays < 1 || validDays > MaxValidDays)
        {
            _dialogs.ShowMessage($"Valid days must be a whole number from 1 to {MaxValidDays}.");
            return;
        }

        var pfxFilePath = await _dialogs.SelectFolderAsync();
        if (pfxFilePath is null) return;
        var hostname = CommonName;
        var subject = $"CN={CommonName}, OU={OrgUnit}, O={Org}, " +
                      $"L={Localilty}, S={State}, C={Country}";
        var rootPassword = RootPwd;
        var certPassword = CertPwd;
        var algorithm = SelectedAlgorithm;
        var keySize = SelectedKeySize;
        var hash = SelectedSignatureHash;
        var selfSigned = SelfSigned;
        var subjectAltNames = SubjectAltNames;

        try
        {
            await Task.Run(() => CertificateGenerator.Generate(
                pfxFilePath, hostname, subject, rootPassword, certPassword,
                validDays, algorithm, keySize, hash,
                selfSigned, subjectAltNames));
        }
        catch (IOException ex)
        {
            _dialogs.ShowMessage(ex.Message);
        }
        catch (Exception ex)
        {
            _dialogs.ShowMessage(ex.Message);
        }
    }

    private bool CanExecute()
    {
        return true;
    }
}