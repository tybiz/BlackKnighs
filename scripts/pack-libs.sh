#!/usr/bin/env bash
# Packs the libraries the Godot client uses (Core, Contracts, Client) into ./packages, the local
# NuGet feed black-knights/nuget.config points at. Every run gets a new 0.1.0-dev.<timestamp> version,
# written to packages/version.props; the game builds against that version, so run this after changing src/.
set -euo pipefail
cd "$(dirname "$0")/.."

suffix="dev.$(date -u +%Y%m%d%H%M%S)"
for project in Core Contracts Client; do
  dotnet pack "src/BlackKnights.$project/BlackKnights.$project.csproj" -c Release -o packages --version-suffix "$suffix" --nologo -v quiet
done
cat > packages/version.props <<PROPS
<Project>
  <PropertyGroup>
    <BlackKnightsLibVersion>0.1.0-$suffix</BlackKnightsLibVersion>
  </PropertyGroup>
</Project>
PROPS
echo "Packed 0.1.0-$suffix into packages/"
