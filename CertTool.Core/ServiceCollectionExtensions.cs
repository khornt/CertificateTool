using CertTool.Backend.LetsEncrypt.Entities;
using CertTool.Backend.LetsEncrypt.IO;
using CertTool.Backend.LetsEncrypt.WebClient;
using CertTool.Backend.OAuthTest;
using CertTool.Models.Jwk;
using CertTool.Services;
using CertTool.Services.Acme;
using CertTool.Services.Porkbun;
using CertTool.Stores;
using CertTool.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace CertTool;

public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Registers all UI-independent services and view models.
    ///     The host must also register an <see cref="IPlatformDialogs" /> implementation.
    /// </summary>
    public static IServiceCollection AddCertToolCore(this IServiceCollection services)
    {
        services.AddSingleton<NavigationStore>();
        services.AddSingleton<JwkCreator>();
        services.AddSingleton<PubKeyHandler>();
        services.AddSingleton<AppConfig>();
        services.AddSingleton<NavigationService<PemConverterViewModel>>(sp =>
            new NavigationService<PemConverterViewModel>(
                sp.GetRequiredService<NavigationStore>(), () => sp.GetRequiredService<PemConverterViewModel>()));
        services.AddSingleton<NavigationService<CreateCertificateViewModel>>(sp =>
            new NavigationService<CreateCertificateViewModel>(
                sp.GetRequiredService<NavigationStore>(), () => sp.GetRequiredService<CreateCertificateViewModel>()));
        services.AddSingleton<NavigationService<SelfSignedCertViewModel>>(sp =>
            new NavigationService<SelfSignedCertViewModel>(
                sp.GetRequiredService<NavigationStore>(), () => sp.GetRequiredService<SelfSignedCertViewModel>()));
        services.AddSingleton<MainViewModel>();
        services.AddTransient<CreateCertificateViewModel>();
        services.AddTransient<PemConverterViewModel>();
        services.AddTransient<SelfSignedCertViewModel>();
        services.AddTransient<TokenViewModel>();
        services.AddHttpClient<PorkbunDnsService>();
        services.AddSingleton<PorkbunCredentialStore>();
        services.AddSingleton<DnsPropagationService>();
        services.AddSingleton<AcmeAccountRepository>();
        services.AddSingleton<IAcmeService, AcmeService>();
        services.AddSingleton<TokenService>();
        services.AddSingleton<TokenValidationService>();
        services.AddSingleton(new AcmeClient(ApiEnvironment.LetsEncryptV2));
        services.AddSingleton<LocalStorage>();
        services.AddSingleton<CertificateExportService>();
        return services;
    }
}