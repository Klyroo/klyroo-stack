#!/usr/bin/env bash
# Bumps build/Version.props across all thirteen Klyroo repositories and updates
# klyroo-agent/packages/agent/package.json to the target SemVer version.
#
#   build/prepare-release.sh 0.2.0 --dry-run
#   build/prepare-release.sh 0.2.0-preview.1
set -euo pipefail

usage() {
  cat <<'EOF'
usage: prepare-release.sh <version> [--dry-run]

Updates build/Version.props across all 13 Klyroo repositories and updates
klyroo-agent/packages/agent/package.json to <version>.

Arguments:
  <version>     SemVer version string, e.g. 0.2.0 or 0.2.0-preview.1
  --dry-run     Print planned version updates without modifying any files.
  -h, --help    Show this help text.
EOF
}

version=""
dry_run=0

while [[ $# -gt 0 ]]; do
  case "$1" in
    --dry-run)
      dry_run=1
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    -*)
      echo "error: unknown option '$1'" >&2
      usage >&2
      exit 2
      ;;
    *)
      if [[ -n "$version" ]]; then
        echo "error: unexpected argument '$1'" >&2
        usage >&2
        exit 2
      fi
      version="$1"
      shift
      ;;
  esac
done

if [[ -z "$version" ]]; then
  echo "error: missing <version>" >&2
  usage >&2
  exit 2
fi

if [[ ! "$version" =~ ^([0-9]+\.[0-9]+\.[0-9]+)(-([0-9A-Za-z.-]+))?$ ]]; then
  echo "error: '$version' is not a valid SemVer version (expected X.Y.Z or X.Y.Z-suffix)" >&2
  exit 2
fi

prefix="${BASH_REMATCH[1]}"
suffix="${BASH_REMATCH[3]:-}"

root="$(cd "$(dirname "$0")/../.." && pwd)"

repos=(
  klyroo-ui
  klyroo-hotkey
  klyroo-query
  klyroo-db
  klyroo-charts
  klyroo-display
  klyroo-form
  klyroo-spreadsheet
  klyroo-guides
  klyroo-table
  klyroo-dashboard
  klyroo-agent
  klyroo-stack
)

read_version() {
  local props="$1" cur_prefix cur_suffix
  cur_prefix=$(sed -n 's:.*<VersionPrefix>\(.*\)</VersionPrefix>.*:\1:p' "$props")
  cur_suffix=$(sed -n 's:.*<VersionSuffix>\(.*\)</VersionSuffix>.*:\1:p' "$props")
  echo "${cur_prefix}${cur_suffix:+-$cur_suffix}"
}

fail=0
for r in "${repos[@]}"; do
  props="$root/$r/build/Version.props"
  if [[ ! -f "$props" ]]; then
    echo "error: missing $props" >&2
    fail=1
  fi
done

agent_pkg="$root/klyroo-agent/packages/agent/package.json"
if [[ ! -f "$agent_pkg" ]]; then
  echo "error: missing $agent_pkg" >&2
  fail=1
fi

if [[ "$fail" -ne 0 ]]; then
  exit 1
fi

if [[ "$dry_run" -eq 1 ]]; then
  echo "[dry-run] Target version: $version (VersionPrefix=$prefix, VersionSuffix=${suffix:-<empty>})"
else
  echo "Updating all ${#repos[@]} repositories to $version (VersionPrefix=$prefix, VersionSuffix=${suffix:-<empty>})..."
fi

update_version_props() {
  local props="$1"
  local tmp="${props}.tmp.$$"

  if grep -q '<VersionSuffix>' "$props"; then
    sed \
      -e "s|<VersionPrefix>[^<]*</VersionPrefix>|<VersionPrefix>${prefix}</VersionPrefix>|" \
      -e "s|<VersionSuffix>[^<]*</VersionSuffix>|<VersionSuffix>${suffix}</VersionSuffix>|" \
      "$props" > "$tmp"
  else
    sed \
      -e "s|<VersionPrefix>[^<]*</VersionPrefix>|<VersionPrefix>${prefix}</VersionPrefix>\n    <VersionSuffix>${suffix}</VersionSuffix>|" \
      "$props" > "$tmp"
  fi
  mv "$tmp" "$props"
}

for r in "${repos[@]}"; do
  props="$root/$r/build/Version.props"
  current=$(read_version "$props")
  if [[ "$dry_run" -eq 1 ]]; then
    echo "  $r/build/Version.props: $current -> $version"
  else
    update_version_props "$props"
    echo "  updated $r/build/Version.props: $current -> $version"
  fi
done

current_pkg_version=$(sed -n 's/^[[:space:]]*"version":[[:space:]]*"\([^"]*\)".*/\1/p' "$agent_pkg" | head -n 1)
if [[ "$dry_run" -eq 1 ]]; then
  echo "  klyroo-agent/packages/agent/package.json: ${current_pkg_version:-<unknown>} -> $version"
else
  tmp="${agent_pkg}.tmp.$$"
  sed -E "s|^([[:space:]]*\"version\":[[:space:]]*\")[^\"]*(\".*)$|\1${version}\2|" "$agent_pkg" > "$tmp"
  mv "$tmp" "$agent_pkg"
  echo "  updated klyroo-agent/packages/agent/package.json: ${current_pkg_version:-<unknown>} -> $version"
fi

if [[ "$dry_run" -eq 1 ]]; then
  echo "[dry-run] No files were modified."
else
  echo "Done. Review diffs and add '## [$version]' sections to each repository's CHANGELOG.md before running tag-release.sh."
fi
