#!/bin/sh
set -eu
if ! /usr/sbin/nginx -t >/dev/null 2>&1; then
    /usr/sbin/nginx -t
    exit 1
fi
systemctl reload nginx
