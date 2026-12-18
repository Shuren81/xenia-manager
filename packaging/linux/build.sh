#!/usr/bin/env bash
# Builds publish/linux/xenia_manager_linux.tar.gz and .AppImage.
# Needs the .NET 10 SDK and appimagetool (in PATH or set APPIMAGETOOL).
set -euo pipefail
cd "$(dirname "$0")/../.."

VERSION="${VERSION:-$(date +%F)-$(git rev-parse --short=7 HEAD)}"
OUT=publish/linux
APPDIR="$OUT/AppDir"

rm -rf "$OUT"
mkdir -p "$APPDIR/usr/bin"

# Both apps share one folder: the manager launches BigScreen side by side
for project in XeniaManager XeniaManager.BigScreen; do
    dotnet publish "source/$project/$project.csproj" -c Release -r linux-x64 --self-contained \
        -p:InformationalVersion="$VERSION" ${DEFINE_CONSTANTS:+-p:DefineConstants="$DEFINE_CONSTANTS"} \
        -o "$APPDIR/usr/bin"
done

# Other users must be able to read and run the packaged files
chmod -R a+rX "$APPDIR"

tar -C "$APPDIR/usr/bin" -czf "$OUT/xenia_manager_linux.tar.gz" .

install -m 755 packaging/linux/AppRun "$APPDIR/AppRun"
cp packaging/linux/xenia-manager.desktop packaging/linux/xenia-manager.png "$APPDIR/"
ARCH=x86_64 "${APPIMAGETOOL:-appimagetool}" --no-appstream "$APPDIR" "$OUT/xenia_manager_linux.AppImage"
