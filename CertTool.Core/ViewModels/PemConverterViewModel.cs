using System.Windows.Input;
using CertTool.Models.Jwk;
using CertTool.Services;

namespace CertTool.ViewModels;

public class PemConverterViewModel : ViewModelBase
{
    private readonly IPlatformDialogs _dialogs;

    private readonly JwkCreator _jwkCreator;

    private readonly INavigationService _navigationService;
    private readonly PubKeyHandler _pubKeyHandler;
    private string _fileLabel = "";
    private string _jwk = "";
    private string _kid = "";
    private string _publicKey = "";
    private string _rsaKey = "";
    private string _selectedFilePath = "";

    public PemConverterViewModel(
        JwkCreator jwkCreator,
        PubKeyHandler pubKeyHandler,
        NavigationService<CreateCertificateViewModel> navigationService,
        AppConfig config,
        IPlatformDialogs dialogs)
    {
        _dialogs = dialogs;
        SelectFileCommand = new DelegateCommand(async () => await ExecuteSelectFileCommand());
        CreateJwkFileCommand = new DelegateCommand(async () => await ExecuteCreateJwkCommand());
        SelectCertificateCommand = new DelegateCommand(ExecuteSelectCertificateCommand);

        _jwkCreator = jwkCreator;
        _pubKeyHandler = pubKeyHandler;
        _navigationService = navigationService;


        AlgorithmDropDown = config.RsaKeys;
        NavigateTestPage = new DelegateCommand(ExecuteTestCommand);
        ;
    }

    public ICommand SelectFileCommand { get; private set; }
    public ICommand SelectCertificateCommand { get; private set; }
    public ICommand CreateJwkFileCommand { get; private set; }
    public ICommand NavigateTestPage { get; private set; }


    public string SelectedFilePath
    {
        get => _selectedFilePath;
        set
        {
            _selectedFilePath = value;
            OnPropertyChanged();
        }
    }

    public string FileLabel
    {
        get => _fileLabel;
        set
        {
            _fileLabel = value;
            OnPropertyChanged();
        }
    }


    public string Algorithm
    {
        get => _rsaKey;
        set
        {
            _rsaKey = value;
            OnPropertyChanged();
        }
    }

    public string PublicKey
    {
        get => _publicKey;
        set
        {
            _publicKey = value;
            OnPropertyChanged();
        }
    }


    public string Kid
    {
        get => _kid;
        set
        {
            _kid = value;
            OnPropertyChanged();
        }
    }

    public string Jwk
    {
        get => _jwk;
        set
        {
            _jwk = value;
            OnPropertyChanged();
        }
    }

    public List<string> AlgorithmDropDown { get; }


    private void ExecuteSelectCertificateCommand()
    {
        if (!PreValidateInput()) return;

        var key = _pubKeyHandler.GetPublicKeyFromCertificate(Kid);

        if (string.IsNullOrEmpty(key))
        {
            _dialogs.ShowMessage($"Could not find certificate {Kid} in {CertificateStoreLookup.SearchedStores}.");
            return;
        }


        var response = _jwkCreator.CreateJwk(key, Kid, Algorithm);

        if (response.Success && response.DigDirJwkString != null)
            Jwk = response.DigDirJwkString;
        else
            _dialogs.ShowMessage(response.ErrorCode);
    }

    private async Task ExecuteCreateJwkCommand()
    {
        try
        {
            Kid = Kid.ToUpper();
            //var response = _jwkCreator.CreateJwk(_publicKey, Kid, Algorithm);

            if (!string.IsNullOrEmpty(Jwk))
            {
                var savePath = await _dialogs.SaveFileAsync("certificate.jwk");
                if (savePath != null && _jwkCreator.SaveToFile(Jwk, savePath))
                    _dialogs.ShowMessage("Result saved successfully!");
            }
            else
            {
                _dialogs.ShowMessage("Failed to save Jwk to file");
            }
        }
        catch (Exception ex)
        {
            _dialogs.ShowMessage("Could not save the JWK: " + ex.Message);
        }
    }

    private bool PreValidateInput()
    {
        if (string.IsNullOrEmpty(Kid))
        {
            _dialogs.ShowMessage("Enter Certificate Kid!");

            return false;
        }

        if (string.IsNullOrEmpty(Algorithm))
        {
            _dialogs.ShowMessage("Select RSA Key!");

            return false;
        }

        return true;
    }

    private async Task ExecuteSelectFileCommand()
    {
        try
        {
            if (!PreValidateInput()) return;
            var path = await _dialogs.OpenFileAsync();
            if (path is null) return;
            SelectedFilePath = path;
            FileLabel = "Selected File: " + Path.GetFileName(path);
            PublicKey = _pubKeyHandler.GetPublicKey(path);
            var response = _jwkCreator.CreateJwk(PublicKey, Kid, Algorithm);
            if (response.Success && response.DigDirJwkString is not null)
                Jwk = response.DigDirJwkString;
            else
                _dialogs.ShowMessage(response.ErrorCode ?? "PEM conversion failed.");
        }
        catch (Exception ex)
        {
            _dialogs.ShowMessage("Could not read the file: " + ex.Message);
        }
    }

    private void ExecuteTestCommand()
    {
        _navigationService.Navigate();
    }
}