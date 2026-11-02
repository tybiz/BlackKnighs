#!/usr/bin/env bash
# Starts the whole server stack in Docker (Postgres, Redis, Mailpit, API) for play over the local network,
# waits until the API answers, and prints the address to put into the game's Options on every computer.
# The API creates and upgrades its database on start. Stop it with: docker compose down
set -euo pipefail
cd "$(dirname "$0")/.."

port=8081
docker compose up -d --build

printf "Waiting for the API"
for _ in $(seq 1 90); do
  if curl -fs "http://localhost:$port/health" > /dev/null; then
    echo " - ready"
    break
  fi
  printf "."
  sleep 2
done
if ! curl -fs "http://localhost:$port/health" > /dev/null; then
  echo
  echo "The API did not start; see: docker compose logs app" >&2
  exit 1
fi

# First private IPv4 address of this computer (macOS: ipconfig, Linux: hostname -I).
ip=""
for interface in en0 en1 en2; do
  ip=$(ipconfig getifaddr "$interface" 2>/dev/null || true)
  [ -n "$ip" ] && break
done
[ -z "$ip" ] && ip=$(hostname -I 2>/dev/null | awk '{print $1}' || true)

echo
echo "Server address for Options -> Server, on every computer in this network:"
echo "  http://${ip:-<this computer IP>}:$port"
echo "On this computer http://localhost:$port works too."
echo "Email confirmation codes (open here): http://localhost:8026"
