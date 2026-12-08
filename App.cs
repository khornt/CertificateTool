using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using CertTool.Services;

namespace CertTool;
public class App : Application
{
    private ServiceProvider? _services;
    public override void Initialize() => Styles.Add(new FluentTheme());
    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();
        services.AddCertToolCore();
        services.AddSingleton<AvaloniaPlatformDialogs>();
        services.AddSingleton<IPlatformDialogs>(sp => sp.GetRequiredService<AvaloniaPlatformDialogs>());

        ConfigureButtonStyles();
        ConfigureTextBoxStyles();
        
        _services = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow(_services);
            desktop.Exit += (_, e) =>
            {
                _services.Dispose();
                // Terminate before Avalonia shuts down the dispatcher. On Linux a late DBus message
                // (Tmds.DBus.Protocol) can otherwise hit the stopped dispatcher via Dispatcher.Send
                // and crash the process with an unhandled TaskCanceledException.
                Environment.Exit(e.ApplicationExitCode);
            };        }
        base.OnFrameworkInitializationCompleted();

    }
    
    
    private void ConfigureTextBoxStyles()
    {
        var normal = new SolidColorBrush(Color.Parse("#606060"));
        var hover = new SolidColorBrush(Color.Parse("#808080"));
        var focused = new SolidColorBrush(Color.Parse("#4388C7"));

        // Normal textbox border
        var normalStyle = new Style(x =>
            x.OfType<TextBox>()
                .Template()
                .OfType<Border>()
                .Name("PART_BorderElement"));

        normalStyle.Setters.Add(
            new Setter(Border.BorderBrushProperty, normal));

        normalStyle.Setters.Add(
            new Setter(Border.BorderThicknessProperty, new Thickness(1)));

        Styles.Add(normalStyle);

        // Mouse-over border
        var hoverStyle = new Style(x =>
            x.OfType<TextBox>()
                .Class(":pointerover")
                .Template()
                .OfType<Border>()
                .Name("PART_BorderElement"));

        hoverStyle.Setters.Add(
            new Setter(Border.BorderBrushProperty, hover));

        Styles.Add(hoverStyle);

        // Focused textbox border
        var focusStyle = new Style(x =>
            x.OfType<TextBox>()
                .Class(":focus")
                .Template()
                .OfType<Border>()
                .Name("PART_BorderElement"));

        focusStyle.Setters.Add(
            new Setter(Border.BorderBrushProperty, focused));

        focusStyle.Setters.Add(
            new Setter(Border.BorderThicknessProperty, new Thickness(1)));

        Styles.Add(focusStyle);
    }

    
    private void ConfigureButtonStyles()
    {
        var normal = new SolidColorBrush(Color.Parse("#353535"));
        var hover = new SolidColorBrush(Color.Parse("#505050"));
        var pressed = new SolidColorBrush(Color.Parse("#252525"));

        Styles.Add(new Style(x => x.OfType<Button>())
        {
            Setters =
            {
                new Setter(Button.BackgroundProperty, normal),
                new Setter(Button.ForegroundProperty, Brushes.White),
                new Setter(Button.OpacityProperty, 1.0),
                new Setter(Button.BorderBrushProperty,
                    new SolidColorBrush(Color.Parse("#606060"))),
                new Setter(Button.BorderThicknessProperty,
                    new Thickness(1))
            }
        });

        Styles.Add(new Style(x => x.OfType<Button>().Class(":pointerover"))
        {
            Setters =
            {
                new Setter(Button.BackgroundProperty, hover),
                new Setter(Button.OpacityProperty, 1.0)
            }
        });

        Styles.Add(new Style(x => x.OfType<Button>().Class(":pressed"))
        {
            Setters =
            {
                new Setter(Button.BackgroundProperty, pressed),
                new Setter(Button.OpacityProperty, 1.0)
            }
        });
    }
    
    
    
}
