#!/usr/bin/env bash
# Builds CertTool as a self-contained single-file app and installs it for the current user:
#   ~/.local/opt/certtool/CertTool               the program
#   ~/.local/bin/certtool                         command-line launcher
#   ~/.local/share/applications/certtool.desktop  application-menu entry
#
# Usage: ./install-linux.sh            build and install (run again to update)
#        ./install-linux.sh --uninstall
set -euo pipefail

APP_DIR="$HOME/.local/opt/certtool"
BIN_LINK="$HOME/.local/bin/certtool"
DESKTOP_FILE="$HOME/.local/share/applications/certtool.desktop"

if [[ "${1:-}" == "--uninstall" ]]; then
    rm -rf "$APP_DIR"
    rm -f "$BIN_LINK" "$DESKTOP_FILE"
    command -v update-desktop-database >/dev/null && update-desktop-database "$HOME/.local/share/applications" || true
    echo "CertTool uninstalled."
    exit 0
fi

case "$(uname -m)" in
    x86_64)  RID=linux-x64 ;;
    aarch64) RID=linux-arm64 ;;
    *) echo "Unsupported architecture: $(uname -m)" >&2; exit 1 ;;
esac

SRC_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "Publishing CertTool for $RID..."
rm -rf "$APP_DIR"
dotnet publish "$SRC_DIR/CertTool.csproj" -c Release -r "$RID" --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$APP_DIR"

mkdir -p "$(dirname "$BIN_LINK")" "$(dirname "$DESKTOP_FILE")"
ln -sf "$APP_DIR/CertTool" "$BIN_LINK"

cat > "$DESKTOP_FILE" <<EOF
[Desktop Entry]
Type=Application
Name=CertTool
GenericName=Certificate Manager
Comment=Convert PEM to JWK, create self-signed and Let's Encrypt certificates
Exec="$APP_DIR/CertTool"
Icon=security-high
Terminal=false
Categories=Utility;Security;
StartupWMClass=CertTool
EOF

command -v update-desktop-database >/dev/null && update-desktop-database "$HOME/.local/share/applications" || true

echo
echo "Installed. Start CertTool from your application menu, or run: certtool"
case ":$PATH:" in
    *":$HOME/.local/bin:"*) ;;
    *) echo "Note: $HOME/.local/bin is not on your PATH, so the 'certtool' command won't be found until you add it." ;;
esac
