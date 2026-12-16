#!/usr/bin/env bash
# Server par ek baar run karo (Ubuntu). Usage: sudo bash setup-server.sh <deploy-user>
set -euo pipefail
DEPLOY_USER="${1:?deploy user ka naam do}"
APP_DIR=/var/www/inventoryapp

mkdir -p "$APP_DIR/data"
chown -R "$DEPLOY_USER":www-data "$APP_DIR"
chmod -R 775 "$APP_DIR"   # www-data ko data/ me write chahiye

cp "$(dirname "$0")/inventoryapp.service" /etc/systemd/system/inventoryapp.service
systemctl daemon-reload
systemctl enable inventoryapp

# Deploy user ko bina password ke sirf restart karne do
echo "$DEPLOY_USER ALL=(root) NOPASSWD: /bin/systemctl restart inventoryapp" > /etc/sudoers.d/inventoryapp
chmod 440 /etc/sudoers.d/inventoryapp
echo "Done. Ab GitHub Actions se deploy chala do."
