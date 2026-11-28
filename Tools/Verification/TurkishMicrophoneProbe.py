"""Explicitly started hardware qualification; this is not a gameplay recorder."""

import argparse
from datetime import datetime, timezone
import json
import os
from pathlib import Path
import sys
import time

ROOT = Path(__file__).resolve().parents[2]
os.environ.setdefault("HF_HOME", str(ROOT / "Temp/Task4/huggingface"))
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")

import numpy as np
import sounddevice as sd

RATE = 16000
PHRASE = (
    "Merhaba, bugün mikrofonu deniyorum. Şehrimizde eğitim ve ulaşım "
    "hizmetlerini geliştirmek istiyoruz."
)


def transcribe(model, samples):
    started = time.perf_counter()
    segments, info = model.transcribe(
        samples, language="tr", task="transcribe", beam_size=5,
        vad_filter=True, condition_on_previous_text=False, word_timestamps=True,
        vad_parameters={"min_silence_duration_ms": 500},
    )
    confirmed = [
        {"start_seconds": s.start, "end_seconds": s.end, "text": s.text.strip(),
         "words": [{"start": w.start, "end": w.end, "text": w.word}
                   for w in (s.words or [])]}
        for s in segments
    ]
    return {
        "text": " ".join(s["text"] for s in confirmed if s["text"]),
        "segments": confirmed,
        "inference_seconds": round(time.perf_counter() - started, 3),
        "language": info.language,
    }


def main():
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--list-devices", action="store_true", help="Enumerate only; no recording")
    mode.add_argument("--prepare", action="store_true", help="Download/load model and test generated silence; no recording")
    mode.add_argument("--record", action="store_true", help="Prompt for RECORD before a bounded live capture")
    parser.add_argument("--device", type=int, help="Input index from --list-devices; default is Windows default")
    parser.add_argument("--seconds", type=int, default=12, choices=range(3, 21), metavar="3..20")
    args = parser.parse_args()

    if args.list_devices:
        for index, device in enumerate(sd.query_devices()):
            if device["max_input_channels"] > 0:
                api = sd.query_hostapis(device["hostapi"])["name"]
                print(f'{index}: {device["name"]} [{api}]')
        print(f"Default input index: {sd.default.device[0]}. No microphone opened.")
        return 0

    from faster_whisper import WhisperModel
    print("Loading multilingual small, CPU INT8, four threads. Microphone is closed.", flush=True)
    started = time.perf_counter()
    model = WhisperModel(
        "small", device="cpu", compute_type="int8", cpu_threads=4, num_workers=1,
        download_root=str(ROOT / "Temp/Task4/models"), local_files_only=not args.prepare,
    )
    print(f"Model loaded in {time.perf_counter() - started:.2f}s.", flush=True)
    empty = transcribe(model, np.zeros(RATE, dtype=np.float32))
    if empty["text"]:
        raise RuntimeError("Generated silence produced text; recognizer qualification failed.")
    print(f'Synthetic silence returned empty text in {empty["inference_seconds"]}s. '
          "This is NOT a physical microphone test.", flush=True)
    if args.prepare:
        print("Prepared. No microphone opened. Turkish accuracy and live latency remain UNVERIFIED.")
        return 0

    device_index = args.device if args.device is not None else sd.default.device[0]
    device = sd.query_devices(device_index, "input")
    sd.check_input_settings(device=device_index, channels=1, dtype="float32", samplerate=RATE)
    print(f'\nSelected microphone: {device_index}: {device["name"]}')
    print(f"DEVELOPMENT HARDWARE TEST: {args.seconds} seconds, no raw audio saved.")
    print("Recognized text and timing will be saved under Logs/Task4.")
    print("Read this aloud only after the RECORDING NOW cue:\n" + PHRASE)
    # The suggested phrase is deliberately never passed as a recognition prompt.
    if input("Type RECORD and press Enter when ready (anything else cancels): ").strip() != "RECORD":
        print("Cancelled. Microphone was never opened.")
        return 0
    for count in (3, 2, 1):
        print(f"Starting in {count}...", flush=True)
        time.sleep(1)
    samples = None
    try:
        print("RECORDING NOW — speak the Turkish test phrase.", flush=True)
        samples = sd.rec(args.seconds * RATE, samplerate=RATE, channels=1,
                         dtype="float32", device=device_index, blocking=True)
        status = sd.get_status()
    finally:
        sd.stop()
        print("MICROPHONE CLOSED.", flush=True)
    if status:
        raise RuntimeError(f"Capture reported {status}; do not accept this as a clean test.")
    audio = samples[:, 0]
    peak = float(np.max(np.abs(audio)))
    rms = float(np.sqrt(np.mean(audio ** 2)))
    result = transcribe(model, audio)
    result.update({
        "utc": datetime.now(timezone.utc).isoformat(),
        "source": "live_sounddevice_microphone",
        "device": device["name"], "device_index": device_index,
        "model": "small", "compute": "cpu/int8", "sample_rate": RATE,
        "capture_seconds": args.seconds, "peak": peak, "rms": rms,
        "raw_audio_saved": False, "human_accuracy_review_required": True,
    })
    samples.fill(0)
    folder = ROOT / "Logs/Task4"
    folder.mkdir(parents=True, exist_ok=True)
    output = folder / ("microphone-" + datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%S%fZ") + ".json")
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False, indent=2))
    print(f"Result: {output}")
    print("Compare the recognized words with what was actually spoken before accepting this engine.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (KeyboardInterrupt, EOFError):
        sd.stop()
        print("Cancelled. Any microphone capture is stopped.")
        raise SystemExit(130)
    except Exception as error:
        sd.stop()
        print(f"FAILED: {error}", file=sys.stderr)
        raise SystemExit(1)
