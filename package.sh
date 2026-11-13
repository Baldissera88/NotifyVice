#!/bin/sh
set -e
cd "$(dirname "$0")"
./build.sh
wixl -a x64 -o NotifyVice.msi NotifyVice.wxs
./patch_msi.sh "$PWD/NotifyVice.msi"
echo PACKAGE_OK
