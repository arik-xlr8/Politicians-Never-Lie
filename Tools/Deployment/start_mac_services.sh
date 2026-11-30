#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
PIDS=()

cleanup() {
  echo ""
  echo "Stopping local macOS services..."
  for pid in "${PIDS[@]:-}"; do
    if kill -0 "$pid" 2>/dev/null; then
      kill "$pid" 2>/dev/null || true
    fi
  done
}
trap cleanup EXIT INT TERM

if [[ -z "${PNL_MCP_HOST_KEY:-}" ]]; then
  PNL_MCP_HOST_KEY="$(openssl rand -hex 32)"
  export PNL_MCP_HOST_KEY
fi

# 1. Ollama (11434)
if ! curl -sf http://127.0.0.1:11434/api/tags >/dev/null 2>&1; then
  if ! command -v ollama >/dev/null 2>&1; then
    echo "Error: ollama not found in PATH. Install Ollama or start Ollama.app first." >&2
    exit 1
  fi
  echo "Starting Ollama on 127.0.0.1:11434..."
  OLLAMA_HOST=127.0.0.1:11434 ollama serve >/tmp/pnl_ollama.log 2>&1 &
  PIDS+=($!)
  sleep 2
else
  echo "Reusing existing Ollama instance on 127.0.0.1:11434."
fi

# 2. PoliticalAI (.NET 9, 5166)
if ! curl -sf http://127.0.0.1:5166/ >/dev/null 2>&1; then
  if [[ -d "/opt/homebrew/opt/dotnet@9/libexec" ]]; then
    export DOTNET_ROOT="/opt/homebrew/opt/dotnet@9/libexec"
    export PATH="/opt/homebrew/opt/dotnet@9/bin:$PATH"
  fi
  if ! command -v dotnet >/dev/null 2>&1; then
    echo "Error: dotnet (.NET 9 SDK) not found. Install with: brew install dotnet@9" >&2
    exit 1
  fi
  echo "Starting PoliticalAI backend on 127.0.0.1:5166..."
  ASPNETCORE_URLS="http://127.0.0.1:5166" dotnet run --project "$REPO_ROOT/Backend/PoliticalAI/PoliticalAI.csproj" >/tmp/pnl_politicalai.log 2>&1 &
  PIDS+=($!)
else
  echo "Reusing existing PoliticalAI instance on 127.0.0.1:5166."
fi

# 3. Python Speech-to-Text (8765)
if ! curl -sf http://127.0.0.1:8765/health >/dev/null 2>&1; then
  echo "Starting Speech-to-Text server on 127.0.0.1:8765..."
  "$REPO_ROOT/Tools/SpeechToText/start_stt.sh" 8765 >/tmp/pnl_stt.log 2>&1 &
  PIDS+=($!)
else
  echo "Reusing existing Speech-to-Text instance on 127.0.0.1:8765."
fi

echo ""
echo "Services started. Logs: /tmp/pnl_ollama.log, /tmp/pnl_politicalai.log, /tmp/pnl_stt.log"
echo "Host MCP key exported in PNL_MCP_HOST_KEY (length: ${#PNL_MCP_HOST_KEY})."
echo "Press Ctrl+C to stop services started by this script."
wait
