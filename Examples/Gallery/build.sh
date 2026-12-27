#!/usr/bin/env bash
# Build the SharpVG gallery: .NET renders the SVGs and pages, then Fable compiles the
# live demos to JavaScript next to them. Serve the output folder over HTTP to view it
# (browsers block JavaScript modules on file:// pages), for example:
#   python3 -m http.server 8765 --directory Examples/Gallery/bin/Debug/net9.0/output
set -euo pipefail

gallery_dir="$(cd "$(dirname "$0")" && pwd)"
repo_root="$(cd "$gallery_dir/../.." && pwd)"
output="$gallery_dir/bin/Debug/net9.0/output"

cd "$repo_root"
dotnet tool restore
dotnet run --project "$gallery_dir/Gallery.fsproj"
dotnet fable "$gallery_dir/Web" --outDir "$output/web/app"
echo "Gallery ready in $output"
