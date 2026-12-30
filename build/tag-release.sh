#!/usr/bin/env bash
# Checks that all thirteen Klyroo repositories are ready to release the same version, then (with --tag) creates the
# annotated v<version> tag in each of them in topological dependency order, and (with --push) pushes the tags
# to origin to trigger each repository's OIDC + SLSA provenance release workflow.
#
#   build/tag-release.sh          check only (dry-run)
#   build/tag-release.sh --tag    check, then create local annotated tags (does not push)
#   build/tag-release.sh --push   check, create local annotated tags, and push in topological order
set -euo pipefail

mode="${1:-}"
if [[ -n "$mode" && "$mode" != "--tag" && "$mode" != "--push" && "$mode" != "--dry-run" ]]; then
  echo "usage: tag-release.sh [--dry-run|--tag|--push]" >&2
  exit 2
fi

root="$(cd "$(dirname "$0")/../.." && pwd)"
# Topological dependency order: foundation first, dependent libraries next, umbrella hub last.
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
  klyroo-agent
  klyroo-table
  klyroo-dashboard
  klyroo-stack
)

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

if [[ -z "$mode" || "$mode" == "--dry-run" ]]; then
  echo "Run again with --tag to create local annotated tags, or --push to tag and push in topological order:"
  echo "  Order: ${repos[*]}"
  exit 0
fi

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

if [[ "$mode" == "--push" ]]; then
  for r in "${repos[@]}"; do
    echo "Pushing $tag to $r..."
    git -C "$root/$r" push origin "$tag"
  done
  echo "Pushed $tag to all ${#repos[@]} repositories in topological order."
else
  echo "Nothing was pushed. To start the releases in topological order:"
  echo "  for r in ${repos[*]}; do git -C \"$root/\$r\" push origin $tag; done"
fi
