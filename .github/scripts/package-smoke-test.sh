#!/usr/bin/env bash
# Pack SharpVG, then install it into a fresh console app pinned to the lowest
# supported FSharp.Core and run it. Catches packages that only work with the
# FSharp.Core of the SDK they were built with.
set -euo pipefail

repo_root="$(cd "$(dirname "$0")/../.." && pwd)"
work_dir="$(mktemp -d)"
min_fsharp_core="8.0.100"
# Private package cache so a previously cached SharpVG of the same version is never reused.
export NUGET_PACKAGES="$work_dir/packages"

dotnet pack "$repo_root/SharpVG/SharpVG.fsproj" --configuration Release --output "$work_dir/pkg"
version="$(ls "$work_dir/pkg" | sed -n 's/^SharpVG\.\([0-9][0-9.]*\)\.nupkg$/\1/p')"

dotnet new console --language "F#" --framework net8.0 --output "$work_dir/app"
cd "$work_dir/app"
cat > Program.fs <<'FS'
open SharpVG
let center = Point.ofInts (50, 50)
let radius = Length.ofInt 30
Circle.create center radius |> Element.create |> Svg.ofElement |> Svg.toString |> printfn "%s"
FS
# Pin FSharp.Core (the SDK adds it implicitly, so update that reference in place).
sed -i.bak "s|</Project>|  <ItemGroup><PackageReference Update=\"FSharp.Core\" Version=\"$min_fsharp_core\" /></ItemGroup>\n</Project>|" app.fsproj
dotnet add package SharpVG --version "$version" --no-restore
dotnet restore --source "$work_dir/pkg" --source https://api.nuget.org/v3/index.json -p:WarningsAsErrors=NU1605
output="$(dotnet run --no-restore)"
echo "$output"
[[ "$output" == *"<circle"* ]]
