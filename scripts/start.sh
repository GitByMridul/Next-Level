#!/usr/bin/env bash
# Daily use: build the Angular app into the API's wwwroot and run everything on ONE port.
# Open http://localhost:5215 afterwards. Your data lives in backend/NextLevel.Api/App_Data/nextlevel.db.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"

echo "Building the web app..."
(cd "$ROOT/frontend/next-level" && npm ci --silent && npx ng build)

rm -rf "$ROOT/backend/NextLevel.Api/wwwroot"
cp -r "$ROOT/frontend/next-level/dist/next-level/browser" "$ROOT/backend/NextLevel.Api/wwwroot"

echo "Starting Next Level on http://localhost:5215"
dotnet run --project "$ROOT/backend/NextLevel.Api" --launch-profile http
