#!/usr/bin/env bash
# Builds the library for Windows and Linux and puts it where osu.Desktop takes it from.
set -euo pipefail
cd "$(dirname "$0")"
out=../osu.Desktop/native
# no paths of this computer in the files
export RUSTFLAGS="--remap-path-prefix=$HOME=/build --remap-path-prefix=$(cd .. && pwd)=/build"
cargo zigbuild --release --locked --target x86_64-pc-windows-gnu
cargo zigbuild --release --locked --target x86_64-unknown-linux-gnu.2.17
mkdir -p "$out/win-x64" "$out/linux-x64"
cp target/x86_64-pc-windows-gnu/release/tsg_pp.dll "$out/win-x64/tsg_pp.dll"
cp target/x86_64-unknown-linux-gnu/release/libtsg_pp.so "$out/linux-x64/libtsg_pp.so"
