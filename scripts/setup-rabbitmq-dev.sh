#!/bin/sh
# Prepares a local RabbitMQ container for AydoganERP. Safe to run more than once.
# Usage: scripts/setup-rabbitmq-dev.sh [container-name]
set -eu

container="${1:-rabbitmq}"
vhost="aydoganerp"
user="aydogan_app"
password="aydogan_app_dev" # Local development only.

ctl() { docker exec "$container" rabbitmqctl -q "$@"; }

ctl list_vhosts --no-table-headers name | grep -qx "$vhost" || ctl add_vhost "$vhost"
ctl list_users --no-table-headers | cut -f1 | grep -qx "$user" || ctl add_user "$user" "$password"
ctl set_permissions -p "$vhost" "$user" ".*" ".*" ".*"

echo "RabbitMQ ready: vhost=$vhost user=$user"
