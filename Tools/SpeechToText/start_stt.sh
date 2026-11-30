#!/usr/bin/env bash
set -euo pipefail

PORT="${1:-8765}"
INSTALL=0
for arg in "$@"; do
  if [[ "$arg" == "--install" ]]; then
    INSTALL=1
  elif [[ "$arg" =~ ^[0-9]+$ ]]; then
    PORT="$arg"
  fi
done

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# Store venv and model cache outside Unity's Temp/ directory so Editor restarts do not wipe them.
CACHE_DIR="${PNL_STT_CACHE_DIR:-$HOME/.cache/politicians-never-lie/stt}"
VENV_DIR="$CACHE_DIR/venv"
MODEL_DIR="${PNL_STT_MODEL:-$CACHE_DIR/whisper-small}"
PYTHON_BIN="${PNL_PYTHON_BIN:-python3.12}"

if [[ "$INSTALL" -eq 1 ]] || [[ ! -x "$VENV_DIR/bin/python" ]]; then
  if ! command -v "$PYTHON_BIN" >/dev/null 2>&1; then
    echo "Error: $PYTHON_BIN not found. Install Python 3.12 (e.g. brew install python@3.12) or set PNL_PYTHON_BIN." >&2
    exit 1
  fi
  mkdir -p "$CACHE_DIR"
  if [[ ! -x "$VENV_DIR/bin/python" ]]; then
    "$PYTHON_BIN" -m venv "$VENV_DIR"
  fi
  "$VENV_DIR/bin/pip" install -r "$SCRIPT_DIR/requirements.txt"
fi

if [[ ! -d "$MODEL_DIR" ]] || [[ -z "$(ls -A "$MODEL_DIR" 2>/dev/null)" ]]; then
  mkdir -p "$MODEL_DIR"
  "$VENV_DIR/bin/python" -c "from faster_whisper import download_model; download_model('small', output_dir='$MODEL_DIR')"
fi

export PNL_STT_MODEL="$MODEL_DIR"
export HF_HOME="$CACHE_DIR/hf_home"
exec "$VENV_DIR/bin/python" "$SCRIPT_DIR/server.py" --port "$PORT"
