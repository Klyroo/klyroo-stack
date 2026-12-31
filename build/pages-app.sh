# Shared by publish-playground.sh and publish-demo.sh, which source it: publishes a standalone Blazor WebAssembly app as static files for a folder of a
# GitHub Pages site. Not to be run by itself.

here="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# normalize_base <path>: with a slash at both ends.
normalize_base() {
  local base="$1"
  [[ "$base" == /* ]] || base="/$base"
  [[ "$base" == */ ]] || base="$base/"
  echo "$base"
}

# publish_app <project> <out> <default-base> <base>: publishes the app into <out>, for the address <base>.
publish_app() {
  local project="$1" out="$2" default_base="$3" base="$4" file work
  # Never empty a folder that is not the output of an earlier run.
  if [[ -e "$out" && -n "$(ls -A "$out")" ]]; then
    [[ -f "$out/index.html" && -f "$out/404.html" && -d "$out/_framework" ]] || { echo "$out exists and is not the output of this script: give an empty or a new folder." >&2; exit 1; }
    rm -rf "${out:?}"/* "$out"/.nojekyll
  fi
  mkdir -p "$out"
  work="$(mktemp -d)"
  # Expanded now: the variable is local.
  trap "rm -rf '$work'" EXIT

  dotnet publish "$project" -c Release -o "$work" --nologo -v:minimal

  [[ -d "$work/wwwroot" ]] || { echo "the publish folder has no wwwroot: the project did not publish as a standalone Blazor WebAssembly app." >&2; exit 1; }
  cp -a "$work/wwwroot/." "$out/"
  # Pages serves the _framework and _content folders as they are.
  touch "$out/.nojekyll"

  # The base path is written in two places: <base href> of index.html and the route restore of 404.html.
  for file in index.html 404.html; do
    sed -i "s#\([\"']\)${default_base}#\1${base}#g" "$out/$file"
  done
}

# add_analytics <out>: Cloudflare Web Analytics, with the token of the docs sites (AnalyticsToken in App.razor, the only place it is written). Empty: none.
add_analytics() {
  local out="$1" app_razor="$here/docs-site/Klyroo.Docs.Site/Components/App.razor" token_line token
  token_line="$(grep -E 'const string AnalyticsToken = "[A-Za-z0-9]*";' "$app_razor")" || { echo "$app_razor has no AnalyticsToken constant made of letters and digits." >&2; exit 1; }
  token="$(sed 's/.*"\(.*\)".*/\1/' <<<"$token_line")"
  [[ -n "$token" ]] || return 0
  sed -i "s#^</body>#    <script type=\"module\" src=\"https://static.cloudflareinsights.com/beacon.min.js\" data-cf-beacon='{\"token\": \"${token}\"}'></script>\n</body>#" "$out/index.html"
  grep -q 'data-cf-beacon' "$out/index.html" || { echo "the analytics snippet was not added: $out/index.html has no </body> line." >&2; exit 1; }
}

# forward_unknown <site-404> <base> <name>: makes the 404 page of the site send the addresses below <base> to the app. Pages only ever serves the 404.html at
# the root of a site, never the one of a folder.
forward_unknown() {
  local site404="$1" base="$2" name="$3" script
  [[ -f "$site404" ]] || { echo "$site404 does not exist: export the site before publishing the $name into it." >&2; exit 1; }
  if grep -q "data-klyroo-$name-forward" "$site404"; then return 0; fi
  script="<script data-klyroo-$name-forward>(function(l){var b='${base}';if(l.pathname.indexOf(b)!==0||l.pathname===b)return;var r=l.pathname.slice(b.length);l.replace(b+'?/'+r.replace(/&/g,'~and~')+(l.search?'&'+l.search.slice(1).replace(/&/g,'~and~'):'')+l.hash);})(window.location);</script>"
  python3 - "$site404" "$script" <<'PY'
import sys
path, script = sys.argv[1], sys.argv[2]
html = open(path, encoding="utf-8").read()
i = html.find("<head>")
if i < 0:
    sys.exit(path + " has no <head>")
i += len("<head>")
open(path, "w", encoding="utf-8").write(html[:i] + script + html[i:])
PY
  echo "Added the $name route forwarding to $site404"
}
