
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Microsoft.Extensions.DependencyInjection;
using CertTool.Services;
using CertTool.ViewModels;

namespace CertTool;

public sealed class MainWindow : Window
{
    private readonly IServiceProvider _services;

    // Hosts every page. Vertical scrolling only; horizontal scrolling is
    // disabled to constrain the page to the available window width.
    private readonly ScrollViewer _scroller = new()
    {
        Background = Brushes.Transparent,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };

    private static readonly FontFamily MonoFont =
        new("Cascadia Mono, Consolas, Courier New, monospace");

    private static readonly IBrush LabelBrush =
        new SolidColorBrush(Color.Parse("#C8D2E0"));

    private static readonly IBrush AccentBrush =
        new SolidColorBrush(Color.Parse("#5EB8FF"));

    private static readonly IBrush AccentRuleBrush =
        new SolidColorBrush(Color.Parse("#405EB8FF"));

    private static readonly IBrush WarningBrush =
        new SolidColorBrush(Color.Parse("#F2B35B"));

    // A "fill" page is sized to the visible height so star rows share
    // the space; its MinHeight decides when scrolling kicks in instead.
    private Control? _fillPage;

    public MainWindow(IServiceProvider services)
    {
        _services = services;

        Title = "CertTool — Certificate Manager";
        Width = 780;
        Height = 820;
        MinWidth = 620;
        MinHeight = 600;

        Background = new SolidColorBrush(Color.Parse("#1E1E1E"));
        Foreground = Brushes.White;

        services.GetRequiredService<AvaloniaPlatformDialogs>().Owner = this;

        var assemblyName = typeof(MainWindow).Assembly.GetName().Name;

        var background = new ImageBrush
        {
            Source = new Bitmap(AssetLoader.Open(
                new Uri(
                    $"avares://{assemblyName}/Images/PemBackground.png"))),
            Stretch = Stretch.UniformToFill,
            // Anchor bottom-right so the chain-of-trust motif stays in
            // view when the window is narrower than the 16:10 artwork.
            AlignmentX = AlignmentX.Right,
            AlignmentY = AlignmentY.Bottom
        };

        // One background behind both navigation and page content.
        var layout = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Background = background
        };

        var tabs = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(14, 14, 14, 6),
            Background = Brushes.Transparent
        };

        tabs.Children.Add(
            NavButton("PEM / JWK", ShowPem));

        tabs.Children.Add(
            NavButton("Let's Encrypt", ShowAcme));

        tabs.Children.Add(
            NavButton("Self-signed", ShowSelfSigned));

        tabs.Children.Add(
            NavButton("OAuth Token", ShowToken));

        Grid.SetRow(tabs, 0);
        layout.Children.Add(tabs);

        Grid.SetRow(_scroller, 1);
        layout.Children.Add(_scroller);

        _scroller.SizeChanged += (_, _) => SyncFillHeight();

        Content = layout;

        ShowPem();
    }

    // fill = true: the page gets exactly the visible height (star rows
    // stretch), but never less than its own MinHeight - below that the
    // scroller takes over.
    private void ShowPage(Control page, bool fill = false)
    {
        _fillPage = fill ? page : null;
        _scroller.Content = page;
        _scroller.Offset = default;
        SyncFillHeight();
    }

    private void SyncFillHeight()
    {
        if (_fillPage is null || _scroller.Bounds.Height <= 0)
            return;

        var margin = _fillPage.Margin;
        _fillPage.Height = Math.Max(0,
            _scroller.Bounds.Height - margin.Top - margin.Bottom);
    }

    private static Button NavButton(string caption, Action action)
    {
        var button = new Button
        {
            Content = caption,
            MinWidth = 120
        };

        button.Click += (_, _) => action();

        return button;
    }

    private static StackPanel Panel() => new()
    {
        Margin = new Thickness(24, 12, 24, 24),
        Spacing = 12,
        Background = Brushes.Transparent,

        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private static TextBlock Heading(string text) => new()
    {
        Text = text,
        FontSize = 21,
        FontWeight = FontWeight.SemiBold
    };

    private static void Field(
        StackPanel parent,
        string label,
        TextBox input)
    {
        parent.Children.Add(new TextBlock
        {
            Text = label
        });

        var container = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("3*,1*")
        };

        Grid.SetColumn(input, 0);
        container.Children.Add(input);

        parent.Children.Add(container);
    }

    private static TextBox BoundText(
        Func<string?> get,
        Action<string> set)
    {
        var box = new TextBox
        {
            Text = get() ?? "",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        box.TextChanged += (_, _) =>
            set(box.Text ?? "");

        return box;
    }

    private static TextBox Password(
        Func<string?> get,
        Action<string> set)
    {
        var box = BoundText(get, set);
        box.PasswordChar = '●';

        return box;
    }

    // Password box with a "Show" toggle to the right.
    private static Grid PasswordInput(
        Func<string?> get,
        Action<string> set)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 10
        };

        var box = Password(get, set);

        box.HorizontalAlignment = HorizontalAlignment.Stretch;

        Grid.SetColumn(box, 0);
        row.Children.Add(box);

        var eye = new CheckBox
        {
            Content = "Show",
            VerticalAlignment = VerticalAlignment.Center
        };

        eye.IsCheckedChanged += (_, _) =>
        {
            box.PasswordChar = eye.IsChecked == true ? '\0' : '●';
        };

        Grid.SetColumn(eye, 1);
        row.Children.Add(eye);

        return row;
    }

    private void ShowAcme()
    {
        var vm = _services
            .GetRequiredService<CreateCertificateViewModel>();

        // Two-column form; the ACME log takes the remaining height and
        // the page scrolls only once the log hits its minimum height.
        var page = new Grid
        {
            Margin = new Thickness(24, 12, 24, 20),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto,*"),
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            ColumnSpacing = 16,
            RowSpacing = 12,
            MinHeight = 480
        };

        void Place(Control control, int row, int column = 0, int span = 1)
        {
            Grid.SetRow(control, row);
            Grid.SetColumn(control, column);
            Grid.SetColumnSpan(control, span);
            page.Children.Add(control);
        }

        Place(Heading("Let's Encrypt certificate (Porkbun DNS-01)"), 0, span: 2);

        Place(LabeledInput("Fully qualified domain name",
            BoundText(() => vm.FQDN, v => vm.FQDN = v)), 1, 0);
        Place(LabeledInput("Contact email",
            BoundText(() => vm.Email, v => vm.Email = v)), 1, 1);

        Place(LabeledInput("Porkbun API key",
            PasswordInput(() => vm.PorkbunApiKey, v => vm.PorkbunApiKey = v)), 2, 0);
        Place(LabeledInput("Porkbun secret API key",
            PasswordInput(() => vm.PorkbunSecretApiKey, v => vm.PorkbunSecretApiKey = v)), 2, 1);

        var keyOptions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14
        };

        var remember = new CheckBox
        {
            Content = "Remember keys on this computer (encrypted with your ACME passphrase)",
            IsChecked = vm.RememberPorkbunKeys,
            VerticalAlignment = VerticalAlignment.Center
        };
        remember.IsCheckedChanged += (_, _) => vm.RememberPorkbunKeys = remember.IsChecked == true;
        keyOptions.Children.Add(remember);

        var savedKeys = new TextBlock
        {
            Text = "Saved keys found: leave the fields empty to use them.",
            Foreground = LabelBrush,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = vm.HasSavedPorkbunKeys
        };
        keyOptions.Children.Add(savedKeys);

        keyOptions.Children.Add(new Button
        {
            Content = "Forget saved keys",
            Command = vm.ForgetPorkbunKeysCommand
        });
        Place(keyOptions, 3, span: 2);

        Place(LabeledInput("PFX password",
            PasswordInput(() => vm.PfxPassword, v => vm.PfxPassword = v)), 4, 0);
        Place(LabeledInput("Confirm PFX password",
            PasswordInput(() => vm.ConfirmPfxPassword, v => vm.ConfirmPfxPassword = v)), 4, 1);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 14,
            Margin = new Thickness(0, 4, 0, 0)
        };

        actions.Children.Add(new Button
        {
            Content = "Create Certificate (Automatic)",
            Command = vm.CreateCertificateCommand
        });

        var mismatch = new TextBlock
        {
            Text = "⚠ Both PFX passwords must match.",
            Foreground = WarningBrush,
            VerticalAlignment = VerticalAlignment.Center,
            IsVisible = !vm.PasswordsMatch
        };

        actions.Children.Add(mismatch);
        Place(actions, 5, span: 2);

        var progress = OutputBox(vm.ChallengeText, minHeight: 120);
        Place(OutputSection("ACME progress", progress), 6, span: 2);

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.ChallengeText))
                progress.Text = vm.ChallengeText;

            if (e.PropertyName == nameof(vm.PasswordsMatch))
                mismatch.IsVisible = !vm.PasswordsMatch;

            if (e.PropertyName == nameof(vm.HasSavedPorkbunKeys))
                savedKeys.IsVisible = vm.HasSavedPorkbunKeys;
        };

        ShowPage(page, fill: true);
    }

    private void ShowPem()
    {
        var vm = _services
            .GetRequiredService<PemConverterViewModel>();

        var panel = Panel();

        panel.Children.Add(
            Heading("PEM certificate to JWK"));

        Field(
            panel,
            "Key identifier (kid)",
            BoundText(() => vm.Kid, v => vm.Kid = v));

        var algorithm = new ComboBox
        {
            ItemsSource = vm.AlgorithmDropDown,
            SelectedIndex = 0,
            HorizontalAlignment = HorizontalAlignment.Left
        };

        algorithm.SelectionChanged += (_, _) =>
            vm.Algorithm =
                algorithm.SelectedItem?.ToString() ?? "";

        vm.Algorithm =
            algorithm.SelectedItem?.ToString() ?? "";

        panel.Children.Add(
            new TextBlock { Text = "RSA algorithm" });

        panel.Children.Add(algorithm);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10
        };

        actions.Children.Add(new Button
        {
            Content = "Open PEM",
            Command = vm.SelectFileCommand
        });

        actions.Children.Add(new Button
        {
            Content = "From certificate store",
            Command = vm.SelectCertificateCommand
        });

        actions.Children.Add(new Button
        {
            Content = "Save JWK",
            Command = vm.CreateJwkFileCommand
        });

        panel.Children.Add(actions);

        var path = new TextBlock
        {
            Text = vm.FileLabel,
            TextWrapping = TextWrapping.Wrap
        };

        panel.Children.Add(path);

        // Long Base64/JWK values now wrap inside the available width.
        var output = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,

            HorizontalAlignment = HorizontalAlignment.Stretch,

            Height = 300,
            Text = vm.Jwk
        };

        ConfigureTextBoxScrolling(output);

        panel.Children.Add(output);

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.Jwk))
                output.Text = vm.Jwk;

            if (e.PropertyName == nameof(vm.FileLabel))
                path.Text = vm.FileLabel;
        };

        ShowPage(panel);
    }

    private void ShowSelfSigned()
    {
        var vm = _services
            .GetRequiredService<SelfSignedCertViewModel>();

        // Two-column form grouped into Subject / Key / Passwords.
        var page = new Grid
        {
            Margin = new Thickness(24, 12, 24, 20),
            RowDefinitions = new RowDefinitions(
                "Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto,Auto"),
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            ColumnSpacing = 16,
            RowSpacing = 10
        };

        void Place(Control control, int row, int column = 0, int span = 1)
        {
            Grid.SetRow(control, row);
            Grid.SetColumn(control, column);
            Grid.SetColumnSpan(control, span);
            page.Children.Add(control);
        }

        Place(Heading("Self-signed certificate"), 0, span: 2);

        Place(SectionHeader("Subject"), 1, span: 2);

        Place(LabeledInput("Common name / hostname",
            BoundText(() => vm.CommonName, v => vm.CommonName = v)), 2, 0);
        Place(LabeledInput("Country",
            BoundText(() => vm.Country, v => vm.Country = v)), 2, 1);

        Place(LabeledInput("Organization",
            BoundText(() => vm.Org, v => vm.Org = v)), 3, 0);
        Place(LabeledInput("Organizational unit",
            BoundText(() => vm.OrgUnit, v => vm.OrgUnit = v)), 3, 1);

        Place(LabeledInput("Locality",
            BoundText(() => vm.Localilty, v => vm.Localilty = v)), 4, 0);
        Place(LabeledInput("State",
            BoundText(() => vm.State, v => vm.State = v)), 4, 1);

        Place(LabeledInput("Subject alternative names (comma separated DNS names / IPs, common name is always included)",
            BoundText(() => vm.SubjectAltNames, v => vm.SubjectAltNames = v)), 5, span: 2);

        Place(SectionHeader("Key and signature"), 6, span: 2);

        var algo = new ComboBox
        {
            ItemsSource = vm.Algorithms,
            SelectedItem = vm.SelectedAlgorithm,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        algo.SelectionChanged += (_, _) =>
        {
            if (algo.SelectedItem is
                CertificateGenerator.KeyAlgorithm value)
            {
                vm.SelectedAlgorithm = value;
            }
        };

        var size = new ComboBox
        {
            ItemsSource = vm.KeySizes,
            SelectedItem = vm.SelectedKeySize,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        size.SelectionChanged += (_, _) =>
        {
            if (size.SelectedItem is int value)
                vm.SelectedKeySize = value;
        };

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.SelectedAlgorithm))
                size.SelectedItem = vm.SelectedKeySize;
        };

        var hash = new ComboBox
        {
            ItemsSource = vm.SignatureHashes,
            SelectedItem = vm.SelectedSignatureHash,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        hash.SelectionChanged += (_, _) =>
            vm.SelectedSignatureHash =
                hash.SelectedItem?.ToString() ?? "SHA256";

        // Three equal columns spanning the full form width.
        var keyRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*"),
            ColumnSpacing = 16
        };

        var algoBlock = LabeledInput("Key algorithm", algo);
        var sizeBlock = LabeledInput("Key size", size);
        var hashBlock = LabeledInput("Signature hash", hash);
        Grid.SetColumn(algoBlock, 0);
        Grid.SetColumn(sizeBlock, 1);
        Grid.SetColumn(hashBlock, 2);
        keyRow.Children.Add(algoBlock);
        keyRow.Children.Add(sizeBlock);
        keyRow.Children.Add(hashBlock);
        Place(keyRow, 7, span: 2);

        var selfSigned = new CheckBox
        {
            Content = "Self-signed server certificate (no root CA, RSA only)",
            IsChecked = vm.SelfSigned
        };

        var rootPassword = LabeledInput("Root CA password",
            PasswordInput(() => vm.RootPwd, v => vm.RootPwd = v));

        void ApplySelfSigned()
        {
            // No root CA is created, so its password is unused and ECDSA is not supported
            algo.IsEnabled = !vm.SelfSigned;
            rootPassword.IsEnabled = !vm.SelfSigned;
        }

        selfSigned.IsCheckedChanged += (_, _) =>
            vm.SelfSigned = selfSigned.IsChecked == true;

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.SelfSigned))
                ApplySelfSigned();
            else if (e.PropertyName == nameof(vm.SelectedAlgorithm))
                algo.SelectedItem = vm.SelectedAlgorithm;
        };
        ApplySelfSigned();

        Place(selfSigned, 8, span: 2);

        Place(SectionHeader("Passwords"), 9, span: 2);

        Place(rootPassword, 10, 0);
        Place(LabeledInput("Certificate password",
            PasswordInput(() => vm.CertPwd, v => vm.CertPwd = v)), 10, 1);

        Place(new Button
        {
            Content = "Generate certificate",
            Command = vm.SelfSignedCertCommand,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0)
        }, 11, span: 2);

        ShowPage(page);
    }

    private void ShowToken()
    {
        var vm = _services.GetRequiredService<TokenViewModel>();

        // Fixed rows for the form; the two output areas share the
        // remaining height (3:2) so the page never needs to scroll.
        var page = new Grid
        {
            Margin = new Thickness(24, 12, 24, 20),
            MinHeight = 520,
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,3*,2*"),
            ColumnDefinitions = new ColumnDefinitions("*,*"),
            ColumnSpacing = 16,
            RowSpacing = 10
        };

        void Place(Control control, int row, int column = 0, int span = 1)
        {
            Grid.SetRow(control, row);
            Grid.SetColumn(control, column);
            Grid.SetColumnSpan(control, span);
            page.Children.Add(control);
        }

        Place(Heading("OAuth token"), 0, span: 2);

        Place(LabeledInput("Token endpoint",
            BoundText(() => vm.TokenEndpoint, value => vm.TokenEndpoint = value)), 1, span: 2);

        Place(LabeledInput("Client ID",
            BoundText(() => vm.ClientId, value => vm.ClientId = value)), 2, 0);
        Place(LabeledInput("Expected audience (aud)",
            BoundText(() => vm.ExpectedAudience, value => vm.ExpectedAudience = value)), 2, 1);

        Place(LabeledInput("Certificate thumbprint",
            BoundText(() => vm.CertificateThumbprint, value => vm.CertificateThumbprint = value)), 3, 0);
        Place(LabeledInput("KID (JWT header, optional)",
            BoundText(() => vm.Kid, value => vm.Kid = value)), 3, 1);

        var tokenActions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(0, 4, 0, 0)
        };
        tokenActions.Children.Add(new Button
        {
            Content = "Get token and copy JSON",
            Command = vm.TokenCommand
        });
        tokenActions.Children.Add(new Button
        {
            Content = "Validate locally",
            Command = vm.ValidateTokenCommand
        });
        Place(tokenActions, 4, span: 2);

        var output = OutputBox(vm.TokenJson, minHeight: 90);
        Place(OutputSection("Token response (JSON)", output), 5, span: 2);

        var validation = OutputBox(vm.ValidationResult, minHeight: 60);
        Place(OutputSection("Validation result", validation), 6, span: 2);

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.TokenJson))
                output.Text = vm.TokenJson;
            if (e.PropertyName == nameof(vm.ValidationResult))
                validation.Text = vm.ValidationResult;
        };

        ShowPage(page, fill: true);
    }

    // Small accent caption with a thin rule, used to group form rows.
    private static Control SectionHeader(string text)
    {
        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 10,
            Margin = new Thickness(0, 6, 0, 0)
        };

        var caption = new TextBlock
        {
            Text = text.ToUpperInvariant(),
            FontSize = 11.5,
            FontWeight = FontWeight.SemiBold,
            LetterSpacing = 1.2,
            Foreground = AccentBrush,
            VerticalAlignment = VerticalAlignment.Center
        };

        var rule = new Border
        {
            Height = 1,
            Background = AccentRuleBrush,
            VerticalAlignment = VerticalAlignment.Center
        };

        Grid.SetColumn(caption, 0);
        Grid.SetColumn(rule, 1);
        header.Children.Add(caption);
        header.Children.Add(rule);
        return header;
    }

    // Compact label-over-input block used by the grid-based pages.
    private static StackPanel LabeledInput(string label, Control input)
    {
        var block = new StackPanel { Spacing = 4 };
        block.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 12.5,
            Foreground = LabelBrush
        });
        block.Children.Add(input);
        return block;
    }

    // Label + output box where the box stretches to the row height.
    private static Grid OutputSection(string label, TextBox box)
    {
        var section = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            RowSpacing = 4
        };
        var caption = new TextBlock
        {
            Text = label,
            FontSize = 12.5,
            Foreground = LabelBrush
        };
        Grid.SetRow(caption, 0);
        Grid.SetRow(box, 1);
        section.Children.Add(caption);
        section.Children.Add(box);
        return section;
    }

    private static TextBox OutputBox(string? text, double minHeight)
    {
        var box = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Top,
            MinHeight = minHeight,
            FontFamily = MonoFont,
            FontSize = 12,
            Text = text ?? ""
        };
        ConfigureTextBoxScrolling(box);
        return box;
    }

    // Attached ScrollViewer properties are supported by Avalonia TextBox.
    private static void ConfigureTextBoxScrolling(TextBox textBox)
    {
        ScrollViewer.SetHorizontalScrollBarVisibility(
            textBox,
            ScrollBarVisibility.Disabled);

        ScrollViewer.SetVerticalScrollBarVisibility(
            textBox,
            ScrollBarVisibility.Auto);
    }
}
