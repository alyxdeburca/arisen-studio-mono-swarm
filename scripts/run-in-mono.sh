#!/bin/bash
# Runs inside the mono:6.12 container as root. $1 = bin folder (relative to src/Arisen Studio Mono), rest = app arguments.
set -u
BIN="/work/src/Arisen Studio Mono/bin/$1"; shift
apt-get update -qq >/dev/null 2>&1; apt-get install -y -qq xvfb openssl libgssapi-krb5-2 >/dev/null 2>&1
cd "$BIN" || exit 9
exec timeout 600 xvfb-run -a mono ArisenStudioMono.exe "$@"
