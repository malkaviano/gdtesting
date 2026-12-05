#!/bin/sh
set -eu

if [ "$#" -lt 1 ] || [ "$#" -gt 2 ]; then
    echo "Usage: run-tests REPOSITORY [BRANCH]" >&2
    exit 2
fi

checkout=$(mktemp -d)
cd "$checkout"
git init --quiet
git pull --quiet --ff-only --depth 1 -- "$1" "${2:-HEAD}"
git log -1 --format='Testing %H %s'

# Resolve this checkout against the packages baked into the image.
dotnet build GdTesting.csproj -c ExportRelease \
    -p:RestoreSources="$NUGET_PACKAGES" -p:NuGetAudit=false
dotnet restore GdTesting.sln --source "$NUGET_PACKAGES" -p:NuGetAudit=false
dotnet build GdTesting.sln --no-restore
"$GODOT_BIN" --headless --path . --import
dotnet test GdTesting.sln --no-build --settings .runsettings -- \
    "RunConfiguration.EnvironmentVariables.GODOT_BIN=$GODOT_BIN" \
    RunConfiguration.TreatNoTestsAsError=true
