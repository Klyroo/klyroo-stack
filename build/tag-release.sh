#!/usr/bin/env bash
# Checks that all thirteen Klyroo repositories are ready to release the same version, then (with --tag) creates the
# annotated v<version> tag in each of them in topological dependency wave order, and (with --push) pushes the tags
# to origin to trigger each repository's OIDC + SLSA provenance release workflow. All the tags go at once: a release
# builds its siblings from source at the same tag, and it gives up when one has no tag after about 15 minutes.
# Approve the publications in wave order, so that each package finds the ones it depends on.
#
#   build/tag-release.sh                       check only (dry-run)
#   build/tag-release.sh --tag                 check, then create local annotated tags (does not push)
#   build/tag-release.sh --push                check, tag, and push every tag
#   build/tag-release.sh --push --wait-nuget   then follow the publication: wait for the NuGet packages, wave by wave
set -euo pipefail

usage() {
  cat <<'EOF'
usage: tag-release.sh [--dry-run|--tag|--push] [--wait-nuget] [--nuget-timeout <sec>] [--nuget-interval <sec>]

Options:
  --dry-run                Validate all 13 repositories and print the wave plan (default).
  --tag                    Validate and create local annotated v<version> tags in all 13 repositories.
  --push                   Validate, tag, and push every tag. The release workflows wait for each other's tag.
  --wait-nuget             When used with --push, poll the NuGet v3 flat container index after the
                           push, wave by wave, until every package is there. Approve the releases
                           meanwhile.
  --nuget-timeout <sec>    Max seconds to wait per wave with --wait-nuget (default: 900).
  --nuget-interval <sec>   Polling interval in seconds with --wait-nuget (default: 15).
  -h, --help               Show this help text.
EOF
}

mode="dry-run"
wait_nuget=0
nuget_timeout=900
nuget_interval=15

while [[ $# -gt 0 ]]; do
  case "$1" in
    --dry-run)
      mode="dry-run"
      shift
      ;;
    --tag)
      mode="tag"
      shift
      ;;
    --push)
      mode="push"
      shift
      ;;
    --wait-nuget)
      wait_nuget=1
      shift
      ;;
    --nuget-timeout)
      [[ $# -ge 2 ]] || { echo "error: --nuget-timeout requires a value" >&2; exit 2; }
      nuget_timeout="$2"
      shift 2
      ;;
    --nuget-interval)
      [[ $# -ge 2 ]] || { echo "error: --nuget-interval requires a value" >&2; exit 2; }
      nuget_interval="$2"
      shift 2
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "error: unknown argument '$1'" >&2
      usage >&2
      exit 2
      ;;
  esac
done

if [[ ! "$nuget_timeout" =~ ^[0-9]+$ || ! "$nuget_interval" =~ ^[0-9]+$ || "$nuget_interval" -lt 1 ]]; then
  echo "error: --nuget-timeout and --nuget-interval must be positive integers" >&2
  exit 2
fi

root="$(cd "$(dirname "$0")/../.." && pwd)"

# Topological dependency waves:
#   Wave 0: independent foundations (UI, Hotkey, Query, DB)
#   Wave 1: libraries depending on Wave 0 (Charts, Display, Form, Spreadsheet, Guides, Table)
#   Wave 2: Dashboard (depends on UI, Query, Charts, Table)
#   Wave 3: Agent (depends on UI, Form, Dashboard, Spreadsheet)
#   Wave 4: Stack umbrella hub (depends on all meta-package libraries)
wave_0=(klyroo-ui klyroo-hotkey klyroo-query klyroo-db)
wave_1=(klyroo-charts klyroo-display klyroo-form klyroo-spreadsheet klyroo-guides klyroo-table)
wave_2=(klyroo-dashboard)
wave_3=(klyroo-agent)
wave_4=(klyroo-stack)

wave_count=5
get_wave_repos() {
  case "$1" in
    0) printf '%s\n' "${wave_0[@]}" ;;
    1) printf '%s\n' "${wave_1[@]}" ;;
    2) printf '%s\n' "${wave_2[@]}" ;;
    3) printf '%s\n' "${wave_3[@]}" ;;
    4) printf '%s\n' "${wave_4[@]}" ;;
  esac
}

# NuGet packages (lowercased for v3-flatcontainer) that downstream waves depend on for each repo.
nuget_packages_for_repo() {
  case "$1" in
    klyroo-ui)          echo "klyroo.ui.tokens klyroo.ui" ;;
    klyroo-hotkey)      echo "klyroo.hotkey" ;;
    klyroo-query)       echo "klyroo.query.core klyroo.query" ;;
    klyroo-db)          echo "klyroo.db.core klyroo.db" ;;
    klyroo-charts)      echo "klyroo.charts.core klyroo.charts" ;;
    klyroo-display)     echo "klyroo.display.core klyroo.display" ;;
    klyroo-form)        echo "klyroo.form.core klyroo.form" ;;
    klyroo-spreadsheet) echo "klyroo.spreadsheet.core klyroo.spreadsheet" ;;
    klyroo-guides)      echo "klyroo.guides.core klyroo.guides" ;;
    klyroo-table)       echo "klyroo.table.core klyroo.table" ;;
    klyroo-dashboard)   echo "klyroo.dashboard.core klyroo.dashboard" ;;
    klyroo-agent)       echo "klyroo.agent.core klyroo.agent" ;;
    klyroo-stack)       echo "klyroo.stack.core klyroo.stack" ;;
  esac
}

repos=("${wave_0[@]}" "${wave_1[@]}" "${wave_2[@]}" "${wave_3[@]}" "${wave_4[@]}")

read_version() {
  local props="$1/build/Version.props" prefix suffix
  prefix=$(sed -n 's:.*<VersionPrefix>\(.*\)</VersionPrefix>.*:\1:p' "$props")
  suffix=$(sed -n 's:.*<VersionSuffix>\(.*\)</VersionSuffix>.*:\1:p' "$props")
  echo "${prefix}${suffix:+-$suffix}"
}

version=$(read_version "$root/klyroo-stack")
if [[ ! "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+ ]]; then
  echo "error: cannot read the version of klyroo-stack/build/Version.props" >&2
  exit 1
fi
tag="v$version"
version_lower="${version,,}"
fail=0
err() { echo "error: $1: $2" >&2; fail=1; }

for r in "${repos[@]}"; do
  dir="$root/$r"
  if ! git -C "$dir" rev-parse --git-dir >/dev/null 2>&1; then err "$r" "not found next to klyroo-stack"; continue; fi
  [ -f "$dir/build/Version.props" ] || { err "$r" "missing build/Version.props"; continue; }
  [ "$(read_version "$dir")" = "$version" ] || err "$r" "version $(read_version "$dir") is not $version"
  [ -f "$dir/CHANGELOG.md" ] && grep -qF "## [$version]" "$dir/CHANGELOG.md" || err "$r" "CHANGELOG.md has no '## [$version]' section"
  [ -z "$(git -C "$dir" status --porcelain --untracked-files=no)" ] || err "$r" "uncommitted tracked changes"
  [ "$(git -C "$dir" rev-parse --abbrev-ref HEAD)" = main ] || err "$r" "not on main"
  if ! git -C "$dir" fetch --quiet origin main --tags; then err "$r" "cannot fetch origin (or a local tag differs from the remote one)"; continue; fi
  [ "$(git -C "$dir" rev-parse HEAD)" = "$(git -C "$dir" rev-parse origin/main)" ] || err "$r" "main differs from origin/main"
  if git -C "$dir" rev-parse -q --verify "refs/tags/$tag" >/dev/null; then err "$r" "tag $tag already exists"; fi
done

if [ "$fail" != 0 ]; then echo "Not ready to tag $tag." >&2; exit 1; fi
echo "All ${#repos[@]} repositories are ready for $tag."

print_waves() {
  local w
  for ((w = 0; w < wave_count; w++)); do
    mapfile -t w_repos < <(get_wave_repos "$w")
    echo "  Wave $w: ${w_repos[*]}"
  done
}

if [[ "$mode" == "dry-run" ]]; then
  echo "Run again with --tag to create local annotated tags, or --push [--wait-nuget] to tag and push in wave order:"
  print_waves
  exit 0
fi

wait_for_wave_nuget() {
  local wave_idx="$1"
  shift
  local wave_repos=("$@")
  local pkgs=() r p
  for r in "${wave_repos[@]}"; do
    for p in $(nuget_packages_for_repo "$r"); do
      pkgs+=("$p")
    done
  done

  echo "Waiting for Wave $wave_idx NuGet packages ($version_lower): ${pkgs[*]}"
  local deadline=$(( $(date +%s) + nuget_timeout ))

  while true; do
    local missing=()
    for p in "${pkgs[@]}"; do
      local url="https://api.nuget.org/v3-flatcontainer/${p}/index.json"
      local body
      if body=$(curl -fsSL --max-time 15 "$url" 2>/dev/null) && printf '%s' "$body" | tr '[:upper:]' '[:lower:]' | grep -Fq "\"${version_lower}\""; then
        continue
      fi
      missing+=("$p")
    done

    if [[ ${#missing[@]} -eq 0 ]]; then
      echo "Wave $wave_idx packages are live on NuGet."
      return 0
    fi

    local now
    now=$(date +%s)
    if [[ "$now" -ge "$deadline" ]]; then
      echo "error: timed out after ${nuget_timeout}s waiting for Wave $wave_idx NuGet packages: ${missing[*]}" >&2
      return 1
    fi

    local remaining=$(( deadline - now ))
    echo "  Still waiting for: ${missing[*]} (${remaining}s remaining)..."
    sleep "$nuget_interval"
  done
}

tagged=()
for r in "${repos[@]}"; do
  if ! git -C "$root/$r" tag -a "$tag" -m "$tag"; then
    echo "error: $r: git tag failed; removing tags already created so a rerun starts clean" >&2
    for t in "${tagged[@]}"; do git -C "$root/$t" tag -d "$tag" >/dev/null; done
    exit 1
  fi
  tagged+=("$r")
done
echo "Tagged $tag in all ${#repos[@]} repositories."

if [[ "$mode" == "push" ]]; then
  for ((w = 0; w < wave_count; w++)); do
    mapfile -t w_repos < <(get_wave_repos "$w")
    echo "=== Pushing Wave $w: ${w_repos[*]} ==="
    for r in "${w_repos[@]}"; do
      echo "Pushing $tag to $r..."
      git -C "$root/$r" push origin "$tag"
    done
  done
  echo "Pushed $tag to all ${#repos[@]} repositories. Approve the releases in this order:"
  print_waves
  if [[ "$wait_nuget" -eq 1 ]]; then
    for ((w = 0; w < wave_count; w++)); do
      mapfile -t w_repos < <(get_wave_repos "$w")
      wait_for_wave_nuget "$w" "${w_repos[@]}"
    done
  fi
else
  echo "Nothing was pushed. Release wave order:"
  print_waves
  echo "To push them, all at once:"
  echo "  for r in ${repos[*]}; do git -C \"$root/\$r\" push origin $tag; done"
fi
