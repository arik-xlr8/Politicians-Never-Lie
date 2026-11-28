# Turkish STT on the second Windows PC

Each player runs their own service at **http://127.0.0.1:8765**. Do not point the client at the Host's computer. Keep the existing Host-local PoliticalAI/Ollama setup separate; this service uses **Whisper Small, Turkish, CPU INT8**, not the scoring LLM.

1. Copy `Tools/SpeechToText` with its relative folder structure into the game/project root on the second PC. Use matching Phase C game builds on both computers. Install **64-bit Python 3.12** with pip and the Python launcher; `py -3.12 --version` should report 3.12.x. [Python's Windows installation guide](https://docs.python.org/3.12/using/windows.html).
2. From that root, run this once **with internet access**:

   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\SpeechToText\Start-Stt.ps1 -Install
   ```

   This creates `Temp/Task4/venv` using Python 3.12, installs the existing pinned `requirements.txt`, downloads the Small model into `Temp/Task4/models`, then starts the service. It does not record audio. If the launcher cannot find Python, append `-PythonPath "C:\path\to\Python312\python.exe"`. A pre-existing environment with the wrong Python version is rejected, not silently replaced. Do not copy a virtual environment from another PC; recreate it locally.
3. Wait for **STT READY**, then check from another terminal:

   ```powershell
   Invoke-RestMethod http://127.0.0.1:8765/health
   ```

   Expect `ready: true`, `model: small`, `language: tr`, `compute: cpu/int8`. Select the intended Windows input microphone, allow desktop microphone access, and launch the game. Speak only after **MIC LIVE — speak now**. Keep the service terminal open while playing; Ctrl+C stops it.

For subsequent **offline STT startup**, retain the environment and model cache, omit `-Install`, and run:

```powershell
$env:HF_HUB_OFFLINE = '1'
$env:TRANSFORMERS_OFFLINE = '1'
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\SpeechToText\Start-Stt.ps1
```

The default startup uses `local_files_only=True`; a missing model fails visibly instead of downloading. The initial setup must finish before going offline. These environment settings apply to the terminal and its children, not machine-wide settings. Offline STT does not make Photon multiplayer an offline service.

No CUDA/GPU installation is needed for this configuration. The pinned PyAV dependency handles resampling; faster-whisper supports CPU INT8 and bundled audio decoding. [faster-whisper documentation](https://github.com/SYSTRAN/faster-whisper).

The service stores model/dependency files, **never microphone WAVs or transcripts**. WAVs travel only over each player's local loopback connection; Fusion receives confirmed text and attribution. Do not expose port 8765 on the LAN. If the port is already in use, inspect the existing STT instance before starting another. If `/health` fails, read the service startup error, verify Python/cache/dependencies, and restart locally; no invented transcript substitutes for a failed segment. A failed game speech stream stays failed for that turn; service recovery is used by a later capture window.

This PC's cached offline startup is automated-test evidence. Installation and physical microphone operation on the second Windows PC still require the manual checks in `TASK7_5_PHASE_C_VERIFICATION.md`.
