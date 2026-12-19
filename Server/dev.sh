#!/usr/bin/env bash
# macOS / Linux:  ./dev.sh setup | server | server --mysql | db | test | migration <Ten> | unity [thu-muc]
cd "$(dirname "$0")" && exec dotnet run tools/dev.cs -- "$@"
