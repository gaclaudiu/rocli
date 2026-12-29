#!/bin/sh
# Installs the latest rocli release for the current user. No root needed.
set -eu

main() {
    base="https://github.com/gaclaudiu/rocli/releases/latest/download"
    dir="${ROCLI_INSTALL_DIR:-$HOME/.local/bin}"

    [ "$(uname -s)" = Linux ] || { echo "This installer is for Linux." >&2; exit 1; }
    case "$(uname -m)" in
        x86_64 | amd64) rid=linux-x64 ;;
        aarch64 | arm64) rid=linux-arm64 ;;
        *) echo "Unsupported processor: $(uname -m)" >&2; exit 1 ;;
    esac

    tmp=$(mktemp -d)
    trap 'rm -rf "$tmp"' EXIT

    curl -fsSL "$base/SHA256SUMS.txt" -o "$tmp/SHA256SUMS.txt"
    line=$(grep "  rocli-[0-9.]*-$rid\.tar\.gz$" "$tmp/SHA256SUMS.txt") || { echo "No build for $rid." >&2; exit 1; }
    file=${line##* }

    echo "Downloading $file..."
    curl -fsSL "$base/$file" -o "$tmp/$file"
    (cd "$tmp" && echo "$line" | sha256sum -c - >/dev/null) || { echo "Checksum mismatch, nothing installed." >&2; exit 1; }

    tar -xzf "$tmp/$file" -C "$tmp" rocli
    mkdir -p "$dir"
    install -m 755 "$tmp/rocli" "$dir/rocli"
    echo "Installed rocli $("$dir/rocli" --version) to $dir/rocli"

    case ":$PATH:" in
        *":$dir:"*) ;;
        *) echo "Add it to your PATH:  export PATH=\"$dir:\$PATH\"  (put this line in ~/.profile)" ;;
    esac
}

main
