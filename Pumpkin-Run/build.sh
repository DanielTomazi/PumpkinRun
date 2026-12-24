#!/bin/bash
# Build usado pela Vercel: instala o SDK do .NET (a imagem padrão não traz) e publica o site estático.
set -euo pipefail

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

if ! command -v dotnet > /dev/null; then
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
    bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$PWD/.dotnet"
    export DOTNET_ROOT="$PWD/.dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi

dotnet publish PumpkinRun.csproj -c Release -o output
