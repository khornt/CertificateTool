# CertTool

Cross-platform desktop tool (Avalonia 11, .NET 10) for working with certificates on Windows and Linux.

- **PEM → JWK**: convert a PEM certificate to a JWK, or look one up in the OS certificate store.
- **Self-signed certificates**: pick key algorithm, size and hash, and write the output to a folder.
- **Let's Encrypt**: issue certificates through ACME DNS-01, with DNS records managed via Porkbun.

## Project layout

- `CertTool.csproj` (repo root): the Avalonia desktop app (`Program`, `App`, `MainWindow`,
  `Services/AvaloniaPlatformDialogs`).
- `CertTool.Core/`: UI-independent library with the ACME/Porkbun backend, view models, commands and services. Dialogs,
  file pickers and the clipboard go through `IPlatformDialogs`. Register everything with `AddCertToolCore()`.

## Build and run

Requires the .NET 10 SDK.

    dotnet build CertTool.slnx
    dotnet run --project CertTool.csproj

### Install on Linux

    ./install-linux.sh

This builds a self-contained single-file binary into `~/.local/opt/certtool`, adds a `certtool` command in
`~/.local/bin` and an entry in the application menu. Run it again to update.

### Uninstall on Linux

    ./install-linux.sh --uninstall

This removes `~/.local/opt/certtool`, the `~/.local/bin/certtool` command and the application-menu entry. Your app data
is kept: ACME account keys in `~/.config/CertTool` and export settings in `~/.local/share/CertTool`. To remove those too
(back up the account keys first if you still need them):

    rm -rf ~/.config/CertTool ~/.local/share/CertTool

### Manual publish

Self-contained publish (run each on its target OS):

    dotnet publish CertTool.csproj -c Release -r win-x64 --self-contained true
    dotnet publish CertTool.csproj -c Release -r linux-x64 --self-contained true

## Configuration

- **Porkbun API keys**: entered on the Let's Encrypt tab. The keys are checked with Porkbun before an order is created.
  With "Remember keys" ticked they are saved encrypted with your ACME passphrase in `porkbun-credentials.json` in the
  app-data folder (`~/.config/CertTool` on Linux, `%APPDATA%\CertTool` on Windows). "Forget saved keys" deletes that
  file.
- **ACME contact email and domain**: entered in the UI.
- **`CERTTOOL_CERTIFICATE_FILE`** (optional): path to a certificate file for PEM → JWK lookup instead of the OS store.
- **Certificate store** (PEM → JWK and OAuth Token, looked up by thumbprint): on Windows `LocalMachine\My`, then
  `CurrentUser\My`. On Linux only the .NET `CurrentUser/My` store (`~/.dotnet/corefx/cryptography/x509stores/my/`) is
  used, because .NET cannot open `LocalMachine/My` there.

## Security notes

- The ACME account key is encrypted with a passphrase (AES-256-GCM) and stored under the user's application-data folder.
  Back that folder up before you move between machines.
- Passphrases and PFX passwords are kept in memory only and never saved.
