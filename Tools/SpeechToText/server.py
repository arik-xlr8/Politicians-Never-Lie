"""Loopback-only, bounded WAV -> Turkish words. No audio/text persistence."""
import argparse
import io
import json
import os
from pathlib import Path
import threading
import time
import wave
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
os.environ.setdefault("HF_HOME", str(ROOT / "Temp/Task4/huggingface"))
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")
MAX_BYTES = 1800000


def decode_wav(body):
    with wave.open(io.BytesIO(body), "rb") as wav:
        rate, channels, frames = wav.getframerate(), wav.getnchannels(), wav.getnframes()
        if wav.getsampwidth() != 2 or channels not in (1, 2) or not 8000 <= rate <= 48000:
            raise ValueError("Expected PCM16 mono/stereo WAV at 8-48 kHz")
        if frames <= 0 or frames > rate * 18:
            raise ValueError("Audio must contain at most 18 seconds")
        # Read one extra frame to detect an incomplete trailing PCM frame, which
        # wave.getnframes() otherwise silently rounds down.
        data = wav.readframes(frames + 1)
        if len(data) != frames * channels * 2:
            raise ValueError("Truncated WAV")
        samples = np.frombuffer(data, dtype="<i2").astype(np.float32).reshape(-1, channels).mean(axis=1) / 32768
        if rate != 16000:
            # Polyphase FFmpeg resampling, already provided by faster-whisper's PyAV dependency.
            import av
            frame = av.AudioFrame.from_ndarray(samples.reshape(1, -1), format="fltp", layout="mono")
            frame.sample_rate = rate
            resampler = av.AudioResampler(format="fltp", layout="mono", rate=16000)
            converted = resampler.resample(frame) + resampler.resample(None)
            samples = np.concatenate([f.to_ndarray()[0] for f in converted])
        return samples


class Recognizer:
    def __init__(self, download=False):
        from faster_whisper import WhisperModel
        # Packaged deployments supply a materialized offline model; developer defaults remain unchanged.
        model_path = os.environ.get("PNL_STT_MODEL", "small")
        self.model = WhisperModel(model_path, device="cpu", compute_type="int8", cpu_threads=4,
                                  num_workers=1, download_root=str(ROOT / "Temp/Task4/models"),
                                  local_files_only=not download)
        self.lock = threading.Lock()
        self.capacity = threading.BoundedSemaphore(2)  # One inference + one waiting peer.

    def transcribe(self, samples):
        started = time.perf_counter()
        with self.lock:
            segments, _ = self.model.transcribe(samples, language="tr", task="transcribe",
                beam_size=5, vad_filter=True, word_timestamps=True, condition_on_previous_text=False,
                vad_parameters={"min_silence_duration_ms": 500, "speech_pad_ms": 300})
            words = [{"start": w.start, "end": w.end, "text": w.word}
                     for segment in segments for w in (segment.words or [])]
        if len(words) > 512 or sum(len(w["text"].encode("utf-8")) for w in words) > 8192:
            raise ValueError("Recognition result too large")
        return {"words": words, "language": "tr", "confirmed": True,
                "latencySeconds": round(time.perf_counter() - started, 3)}


def handler_for(recognizer):
    class Handler(BaseHTTPRequestHandler):
        def setup(self):
            super().setup()
            self.connection.settimeout(10)

        def log_message(self, *_):
            pass  # Do not persist audio, transcript, request metadata, or device names.

        def reply(self, status, data):
            body = json.dumps(data, ensure_ascii=False).encode("utf-8")
            self.send_response(status)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def do_GET(self):
            if self.path != "/health":
                return self.reply(404, {"error": "Unknown endpoint"})
            self.reply(200, {"ready": True, "engine": "faster-whisper", "model": "small",
                             "language": "tr", "compute": "cpu/int8"})

        def do_POST(self):
            if self.path != "/transcribe":
                return self.reply(404, {"error": "Unknown endpoint"})
            if self.headers.get("Origin") or self.headers.get("Content-Type") != "audio/wav":
                return self.reply(415, {"error": "Local audio/wav requests only"})
            try:
                size = int(self.headers.get("Content-Length", "0"))
            except ValueError:
                return self.reply(400, {"error": "Invalid length"})
            if not 44 < size <= MAX_BYTES:
                return self.reply(413, {"error": "Audio body size out of bounds"})
            if not recognizer.capacity.acquire(blocking=False):
                return self.reply(503, {"error": "Recognizer busy; retry later"})
            samples = None
            try:
                body = self.rfile.read(size)
                if len(body) != size:
                    raise ValueError("Truncated request")
                samples = decode_wav(body)
                result = recognizer.transcribe(samples)
                self.reply(200, result)
            except (ValueError, wave.Error, EOFError):
                self.reply(400, {"error": "Invalid WAV or oversized result"})
            except (BrokenPipeError, ConnectionResetError):
                pass
            except Exception as error:
                print("STT failed: " + type(error).__name__, flush=True)
                self.reply(500, {"error": "Transcription failed; no result substituted"})
            finally:
                if samples is not None:
                    samples.fill(0)
                recognizer.capacity.release()
    return Handler


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--download", action="store_true", help="Allow initial model download")
    args = parser.parse_args()
    recognizer = Recognizer(args.download)
    empty = recognizer.transcribe(np.zeros(16000, np.float32))
    if empty["words"]:
        raise RuntimeError("Silence check failed")
    server = ThreadingHTTPServer(("127.0.0.1", args.port), handler_for(recognizer))
    server.daemon_threads = True
    print(f"STT READY http://127.0.0.1:{args.port} — small / Turkish / CPU INT8; no audio saved", flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()
