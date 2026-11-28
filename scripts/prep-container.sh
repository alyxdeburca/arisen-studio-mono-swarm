#!/bin/bash
# mono:6.12 is Debian buster (EOL): point apt at the archive, then install xvfb and friends.
cat /etc/os-release | head -2
sed -i 's|deb.debian.org|archive.debian.org|g; s|security.debian.org/debian-security|archive.debian.org/debian-security|g; s|security.debian.org|archive.debian.org|g; /buster-updates/d' /etc/apt/sources.list /etc/apt/sources.list.d/* 2>/dev/null
echo 'Acquire::Check-Valid-Until "false";' > /etc/apt/apt.conf.d/99noexpire
apt-get update -o Acquire::Check-Valid-Until=false 2>&1 | tail -3
apt-get install -y --no-install-recommends xvfb xauth openssl libgssapi-krb5-2 fonts-dejavu-core fonts-open-sans fontconfig 2>&1 | tail -3
which xvfb-run
echo "FC-DIAG installed fonts:"; fc-list : family style file | grep -i "dejavu\|open" | sort | head -20
echo "FC-DIAG match DejaVu Sans:bold -> $(fc-match 'DejaVu Sans:bold' file style)"
echo "FC-DIAG match Open Sans:bold -> $(fc-match 'Open Sans:bold' file style)"
