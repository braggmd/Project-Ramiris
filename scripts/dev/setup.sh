#!/usr/bin/env bash
# Install Godot 4.7.2 .NET (mono) and the .NET 8 SDK into the user cache.
# Idempotent: a second run reuses cached downloads and skips completed steps.
# Export templates are installed when the download succeeds.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
# shellcheck disable=SC1091
. "$(dirname "$0")/env.sh"

GODOT_VERSION="4.7.2"
GODOT_TAG="4.7.2-stable"
CACHE="${XDG_CACHE_HOME:-$HOME/.cache}/remiris-dev"
DATA="${XDG_DATA_HOME:-$HOME/.local/share}/remiris-dev"
GODOT_DIR="$DATA/godot-$GODOT_VERSION"
# Godot .NET looks up export templates under "<version>.stable.mono", not "<version>.stable".
TEMPLATE_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/godot/export_templates/${GODOT_VERSION}.stable.mono"
GODOT_ZIP="Godot_v${GODOT_TAG}_mono_linux_x86_64.zip"
TPL_FILE="Godot_v${GODOT_TAG}_mono_export_templates.tpz"
RELEASE_BASE="https://github.com/godotengine/godot/releases/download/${GODOT_TAG}"

mkdir -p "$CACHE" "$GODOT_DIR" "$HOME/.local/bin"

download() {
  local url="$1" dest="$2"
  if [[ -s "$dest" ]]; then
    echo "cached $(basename "$dest")"
    return
  fi
  echo "downloading $(basename "$dest")"
  curl -fL --retry 3 --retry-delay 2 -o "$dest.partial" "$url"
  mv "$dest.partial" "$dest"
}

install_dotnet() {
  if [[ -x "$DOTNET_ROOT/dotnet" ]] && "$DOTNET_ROOT/dotnet" --list-sdks 2>/dev/null | grep -q '^8\.'; then
    echo "dotnet 8 SDK already present ($DOTNET_ROOT)"
    return
  fi
  local installer="$CACHE/dotnet-install.sh"
  if [[ ! -s "$installer" ]]; then
    curl -fsSL "https://dot.net/v1/dotnet-install.sh" -o "$installer"
  fi
  bash "$installer" --channel 8.0 --install-dir "$DOTNET_ROOT"
}

install_godot() {
  local marker="$GODOT_DIR/.installed"
  if [[ -f "$marker" ]]; then
    echo "Godot $GODOT_VERSION already unpacked"
    return
  fi
  download "$RELEASE_BASE/$GODOT_ZIP" "$CACHE/$GODOT_ZIP"
  unzip -qo "$CACHE/$GODOT_ZIP" -d "$GODOT_DIR"
  find "$GODOT_DIR" -type f -name 'Godot_v*' -exec chmod +x {} +
  touch "$marker"
}

godot_bin() {
  find "$GODOT_DIR" -type f -name "Godot_v${GODOT_TAG}_mono_linux.x86_64" | head -n 1
}

install_templates() {
  if [[ -e "$TEMPLATE_DIR/version.txt" || -e "$TEMPLATE_DIR/linux_release.x86_64" ]]; then
    echo "export templates already present"
    return
  fi
  download "$RELEASE_BASE/$TPL_FILE" "$CACHE/$TPL_FILE"
  local extract="$CACHE/tpl-extract"
  rm -rf "$extract"
  mkdir -p "$extract" "$TEMPLATE_DIR"
  unzip -qo "$CACHE/$TPL_FILE" -d "$extract"
  if [[ -d "$extract/templates" ]]; then
    cp -a "$extract/templates/." "$TEMPLATE_DIR/"
  else
    cp -a "$extract/." "$TEMPLATE_DIR/"
  fi
  rm -rf "$extract"
  echo "export templates installed"
}

write_wrappers() {
  local bin="$1"
  local quoted
  quoted="$(printf '%q' "$bin")"
  cat > "$HOME/.local/bin/godot" << EOF
#!/bin/sh
export DOTNET_ROOT="\${DOTNET_ROOT:-\$HOME/.dotnet}"
export PATH="\$DOTNET_ROOT:\$HOME/.local/bin:\$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
exec $quoted "\$@"
EOF
  cat > "$HOME/.local/bin/dotnet" << 'EOF'
#!/bin/sh
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$HOME/.local/bin:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
exec "$DOTNET_ROOT/dotnet" "$@"
EOF
  chmod +x "$HOME/.local/bin/godot" "$HOME/.local/bin/dotnet"
  if [[ -w /usr/local/bin ]]; then
    cp "$HOME/.local/bin/godot" /usr/local/bin/godot
    cp "$HOME/.local/bin/dotnet" /usr/local/bin/dotnet
    chmod 755 /usr/local/bin/godot /usr/local/bin/dotnet
  elif command -v sudo >/dev/null 2>&1 && sudo -n true 2>/dev/null; then
    sudo cp "$HOME/.local/bin/godot" /usr/local/bin/godot
    sudo cp "$HOME/.local/bin/dotnet" /usr/local/bin/dotnet
    sudo chmod 755 /usr/local/bin/godot /usr/local/bin/dotnet
  else
    echo "wrappers are in ~/.local/bin (not on the default PATH; source scripts/dev/env.sh)"
  fi
}

persist_shell_env() {
  local rc="$HOME/.bashrc"
  local marker="# remiris-dev-env"
  if [[ -f "$rc" ]] && grep -q "$marker" "$rc"; then
    return
  fi
  cat >> "$rc" << 'EOF'
# remiris-dev-env
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$HOME/.local/bin:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
EOF
}

start=$(date +%s)
install_dotnet
install_godot
bin="$(godot_bin)"
if [[ -z "$bin" ]]; then
  echo "Godot binary not found under $GODOT_DIR" >&2
  exit 1
fi
write_wrappers "$bin"
persist_shell_env
if ! install_templates; then
  echo "WARNING: export templates were not installed (Godot and the SDK are still usable)" >&2
fi
(
  cd "$ROOT"
  "$DOTNET_ROOT/dotnet" restore RemirisTest.sln
)
import_project() {
  if find "$ROOT/.godot/imported" -type f -name '*.ctex' 2>/dev/null | grep -q .; then
    echo "Godot resources already imported"
    return
  fi
  echo "importing Godot resources"
  "$HOME/.local/bin/godot" --headless --path "$ROOT" --import
}
import_project
end=$(date +%s)
echo "setup_elapsed_sec=$((end - start))"
echo "dotnet: $("$DOTNET_ROOT/dotnet" --version)"
echo "godot: $("$HOME/.local/bin/godot" --version)"
echo "templates: $TEMPLATE_DIR"
