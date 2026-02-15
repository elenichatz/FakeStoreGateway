#!/usr/bin/env bash
set -euo pipefail

docker compose exec -T db psql -U fakestore -d fakestore -c '\d+ "Products"'
