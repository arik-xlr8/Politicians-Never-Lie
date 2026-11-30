# macOS Development & Testing Setup

This guide explains how to build and run **Politicians Never Lie** natively on macOS (Apple Silicon / Intel).

## Prerequisites

1. **Unity 6** (project targets `6000.3.9f1`; newer Unity 6 editors also compile cleanly).
2. **Photon Fusion 2 App ID** — `Assets/Photon/Fusion/Resources/PhotonAppSettings.asset` is intentionally gitignored. Provision your Fusion 2 App ID locally via **Tools → Fusion → Fusion Hub** inside Unity.
3. **Local AI & Speech Services** (for Host / full match testing):
   ```bash
   brew install dotnet@9 python@3.12 ollama
   ollama pull llama3.1:8b
   ```

## Starting Local Services

Run all three loopback services (Ollama `11434`, PoliticalAI `5166`, and Turkish Whisper STT `8765`) with one command:

```bash
./Tools/Deployment/start_mac_services.sh
```

Or start only Speech-to-Text (sufficient for a Client-only Mac):

```bash
./Tools/SpeechToText/start_stt.sh --install
```

The STT script stores its Python 3.12 virtual environment and Whisper `small` model under `~/.cache/politicians-never-lie/stt` (outside Unity's `Temp/` folder so Editor restarts do not delete it).

## Two-Window Local Testing on One Mac

After building a macOS standalone player (`PoliticiansNeverLie.app`), you can test Host and Client side-by-side on a single Mac:

```bash
open -n /path/to/PoliticiansNeverLie.app --args -screen-fullscreen 0 -screen-width 960 -screen-height 600
open -n /path/to/PoliticiansNeverLie.app --args -screen-fullscreen 0 -screen-width 960 -screen-height 600
```

Grant macOS microphone permission when prompted, create a room as **Host** in the first window, and join the same room as **Client** in the second window.
