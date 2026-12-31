#!/usr/bin/env bash
# Publishes the Klyroo playground (playground/Klyroo.Playground, a standalone Blazor WebAssembly app) as static files ready for GitHub Pages.
#
#   build/publish-playground.sh <out-dir> [base-path] [site-404]
#
# base-path is where the files will be served (default /playground/, which is https://klyroo.xyz/playground/).
# Use / for a server that serves the playground at its root. The script writes:
#   - the app (index.html, _framework/, app.css, the self-hosted fonts, the sample files) with <base href> set to base-path and, when App.razor of
#     the docs site has a token, the Cloudflare Web Analytics snippet;
#   - <route>/index.html for every page of the app; these files and index.html hold the HTML of their page, which shows while the app starts;
#   - 404.html, the GitHub Pages fallback: Pages has no server routes, so an address such as <base-path>table/ lands on 404.html, which sends the
#     route to index.html as ?/table/ and index.html puts the address back before Blazor starts (a reload or a deep link then works);
#   - .nojekyll, so Pages serves the _framework and _klyroo folders as they are.
# The stack Pages workflow can copy <out-dir> to /playground/ next to the showcase it publishes at the root of klyroo-stack.
# GitHub Pages only ever serves the 404.html at the root of the site, never the one below /playground/. When the playground is published inside
# a larger site, pass that site's 404.html as site-404: the script adds the same route forwarding to it for addresses below base-path.
#
# The sibling repositories (klyroo-ui, klyroo-query, ...) are expected next to klyroo-stack, like for the other projects of this repository.
# The first build downloads the Tailwind CLI, the fonts and the icons and keeps them in ~/.klyroo (set KlyrooOffline=true to forbid the network).
set -euo pipefail

if [[ $# -lt 1 || $# -gt 3 ]]; then
  echo "usage: $0 <out-dir> [base-path] [site-404]" >&2
  exit 2
fi

source "$(dirname "$0")/pages-app.sh"
base="$(normalize_base "${2:-/playground/}")"
publish_app "$here/playground/Klyroo.Playground/Klyroo.Playground.csproj" "$1" "/playground/" "$base"
out="$(cd "$1" && pwd)"
add_analytics "$out"

# The HTML of each page, drawn by the same components: index.html for the home page and <route>/index.html for the others (<base-path>table/index.html, ...).
# A visitor reads the page while WebAssembly starts behind it, and Pages serves a deep link with a 200, so a shared address is a real page for
# crawlers, link checkers and link previews. Addresses that are not a page (a typo, a removed page) still land on 404.html.
dotnet run --project "$here/build/Klyroo.Playground.Prerender" -c Release -- "$out" "$base"

# The site's own 404 page forwards the playground's addresses (Pages ignores <out-dir>/404.html when the playground sits below a site).
if [[ $# -eq 3 ]]; then forward_unknown "$3" "$base" playground; fi

echo "Published the playground to $out for the base path $base"
du -sh "$out" | cut -f1 | sed 's/^/Size on disk: /'
