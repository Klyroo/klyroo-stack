#!/usr/bin/env bash
# Publishes the live demo of the klyroo-admin template (demo/Klyroo.Demo, a standalone Blazor WebAssembly app) as static files ready for GitHub Pages.
#
#   build/publish-demo.sh <out-dir> [base-path] [site-404]
#
# base-path is where the files will be served (default /demo/, which is https://klyroo.xyz/demo/). The script writes:
#   - the app, with <base href> set to base-path and, when App.razor of the docs site has a token, the Cloudflare Web Analytics snippet;
#   - <route>/index.html for every page of the app without a parameter, so that a shared address is answered with a 200 and starts the app there;
#   - 404.html and .nojekyll, like build/publish-playground.sh: an address such as <base-path>customers/<id> lands on 404.html, which starts the app and
#     puts the address back. When the demo is published inside a larger site, pass that site's 404.html as site-404: it forwards these addresses.
#
# The sibling repositories (klyroo-ui, klyroo-query, ...) are expected next to klyroo-stack, like for the other projects of this repository.
set -euo pipefail

if [[ $# -lt 1 || $# -gt 3 ]]; then
  echo "usage: $0 <out-dir> [base-path] [site-404]" >&2
  exit 2
fi

source "$(dirname "$0")/pages-app.sh"
base="$(normalize_base "${2:-/demo/}")"
publish_app "$here/demo/Klyroo.Demo/Klyroo.Demo.csproj" "$1" "/demo/" "$base"
out="$(cd "$1" && pwd)"
add_analytics "$out"

# The app has no server and keeps its data in the browser: every page starts from the same file.
routes="$(grep -hoE '^@page "/[^"{]+"' "$here"/templates/Klyroo.Templates/content/klyroo-admin/Ui/Pages/*.razor | sed 's/^@page "\/\(.*\)"$/\1/' | grep -vxE 'error|not-found' | sort -u)"
[[ -n "$routes" ]] || { echo "no page of the template has a route: the addresses of the demo would all answer 404." >&2; exit 1; }
for route in $routes; do
  mkdir -p "$out/$route"
  cp "$out/index.html" "$out/$route/index.html"
done

if [[ $# -eq 3 ]]; then forward_unknown "$3" "$base" demo; fi

echo "Published the demo to $out for the base path $base, with $(wc -w <<<"$routes") pages"
du -sh "$out" | cut -f1 | sed 's/^/Size on disk: /'
