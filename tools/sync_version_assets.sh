#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
root_dir="${1:-$script_dir/..}"
version="${2:-}"

# Убираем возможные кавычки и завершающие слеши
root_dir="${root_dir%\"}"
root_dir="${root_dir#\"}"
root_dir="${root_dir%\'}"
root_dir="${root_dir#\'}"
root_dir="${root_dir%/}"

props_path="$root_dir/version.props"
svg_path="$root_dir/.github/assets/animated_header.svg"

if [[ -z "$version" && -f "$props_path" ]]; then
    version="$(sed -n 's/.*<AppVersion>\([^<]*\)<\/AppVersion>.*/\1/p' "$props_path" | head -n 1 | tr -d '\r[:space:]')"
fi

if [[ -n "$version" && -f "$svg_path" ]]; then
    escaped_version="$(printf '%s' "$version" | sed -e 's/[&|\\]/\\&/g')"
    tmp_file="$(mktemp "${svg_path}.XXXXXX")"
    trap 'rm -f "$tmp_file"' EXIT

    sed -E "s|LIVE CORE ENGINE v[0-9.]+|LIVE CORE ENGINE v${escaped_version}|g" "$svg_path" > "$tmp_file"

    if ! cmp -s "$svg_path" "$tmp_file"; then
        chmod 644 "$tmp_file"
        mv "$tmp_file" "$svg_path"
        trap - EXIT
        printf 'SyncSvgVersion: Successfully updated animated_header.svg to v%s\n' "$version"
    fi
fi
