#!/usr/bin/env bash
# Builds the Windows Agent (win-x64) in two flavours and stages the web download.
#   standalone : RECOMMENDED. self-contained single exe (~44 MB zip) — no runtime needed. Too big for Cloudflare static
#                assets (25 MiB/file limit) → published on GitHub Releases (STANDALONE_URL, defaults to that release asset).
#   lite       : framework-dependent single exe (~0.3 MB) — needs .NET 10 Desktop Runtime x64. Served from the website.
# Both contain the prerequisite phase (WinGet check/install) inside the one Agent exe.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="${VERSION:-0.2.0}"
STANDALONE_URL="${STANDALONE_URL-https://github.com/phu-cd/my-workstation/releases/download/v${VERSION}/MyWorkstation-Agent-${VERSION}-win-x64-standalone.zip}"
OUT="$ROOT/artifacts/agent"
PROJ="$ROOT/apps/windows-agent/src/Agent.App/Agent.App.csproj"
CLI="$ROOT/apps/windows-agent/src/Agent.Cli/Agent.Cli.csproj"
WEB_DL="$ROOT/apps/web/public/downloads"
rm -rf "$OUT" && mkdir -p "$OUT" "$WEB_DL"

common=(-c Release -r win-x64 -p:PublishSingleFile=true -p:DebugType=none -p:Version="$VERSION")
dotnet publish "$PROJ" "${common[@]}" --self-contained false -o "$OUT/lite"
dotnet publish "$CLI"  "${common[@]}" --self-contained false -o "$OUT/lite"
dotnet publish "$PROJ" "${common[@]}" --self-contained true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "$OUT/standalone"

for flavour in lite standalone; do
  cp "$ROOT/docs/AGENT_README.txt" "$OUT/$flavour/README.txt"
done

python3 - "$OUT" "$VERSION" "$WEB_DL" "$STANDALONE_URL" <<'PY'
import hashlib, json, os, sys, zipfile, datetime, shutil
out, version, web_dl, standalone_url = sys.argv[1:5]
def mkzip(flavour):
    name = f"MyWorkstation-Agent-{version}-win-x64-{flavour}.zip"
    path = os.path.join(out, name)
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        src = os.path.join(out, flavour)
        for f in sorted(os.listdir(src)):
            z.write(os.path.join(src, f), f)
    data = open(path, "rb").read()
    return {"fileName": name, "sizeBytes": len(data), "sha256": hashlib.sha256(data).hexdigest()}
lite, standalone = mkzip("lite"), mkzip("standalone")
built = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
manifest = {
  "version": version, "builtAt": built,
  "variants": [
    {**standalone, "id": "standalone", "recommended": True, "runtime": "self-contained (không cần cài .NET)", "url": standalone_url or None},
    {**lite, "id": "lite", "recommended": False, "runtime": ".NET 10 Desktop Runtime x64 (framework-dependent)", "url": f"/downloads/{lite['fileName']}"},
  ],
}
LIMIT = 25 * 1024 * 1024
for v in manifest["variants"]:
    v["fitsCloudflareStaticAssets"] = v["sizeBytes"] <= LIMIT
for f in os.listdir(web_dl):
    if f.startswith("MyWorkstation-Agent-"): os.remove(os.path.join(web_dl, f))
shutil.copy(os.path.join(out, lite["fileName"]), web_dl)
json.dump(manifest, open(os.path.join(web_dl, "agent-release.json"), "w"), indent=2)
json.dump(manifest, open(os.path.join(out, "agent-release.json"), "w"), indent=2)
print(json.dumps(manifest, indent=2))
PY
