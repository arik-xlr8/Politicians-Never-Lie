"""Synthetic transport/failure checks. No microphone or persisted audio."""
import http.client
import io
import json
import threading
import unittest
import wave
from unittest.mock import patch

import numpy as np
import server


def audio(frames=160, channels=1):
    data = io.BytesIO()
    with wave.open(data, "wb") as wav:
        wav.setnchannels(channels)
        wav.setsampwidth(2)
        wav.setframerate(16000)
        wav.writeframes(bytes(frames * channels * 2))
    return data.getvalue()


class FailingRecognizer:
    def __init__(self):
        self.capacity = threading.BoundedSemaphore(2)
        self.fail = True

    def transcribe(self, samples):
        if self.fail:
            raise RuntimeError("synthetic inference failure")
        return {"words": [], "language": "tr", "confirmed": True}


class ReliabilityTests(unittest.TestCase):
    def test_partial_pcm_frame_is_rejected(self):
        data = bytearray(audio(2))
        data.extend(b"x")
        data[4:8] = (len(data) - 8).to_bytes(4, "little")
        data[40:44] = (5).to_bytes(4, "little")
        with self.assertRaises(ValueError):
            server.decode_wav(data)

    def test_short_stereo_and_truncated_wav(self):
        self.assertEqual(len(server.decode_wav(audio(80, 2))), 80)
        for data in (audio()[:-1], audio()[:30], b"not a wav"):
            with self.assertRaises((ValueError, wave.Error, EOFError)):
                server.decode_wav(data)

    def test_inference_failure_clears_samples_and_capacity_recovers(self):
        recognizer = FailingRecognizer()
        host = server.ThreadingHTTPServer(("127.0.0.1", 0), server.handler_for(recognizer))
        thread = threading.Thread(target=host.serve_forever, daemon=True)
        thread.start()
        samples = np.full(160, .25, np.float32)
        def send():
            connection = http.client.HTTPConnection("127.0.0.1", host.server_port, timeout=3)
            try:
                connection.request("POST", "/transcribe", audio(), {"Content-Type": "audio/wav"})
                response = connection.getresponse()
                return response.status, json.loads(response.read())
            finally:
                connection.close()
        try:
            with patch.object(server, "decode_wav", return_value=samples):
                status, value = send()
                self.assertEqual(status, 500)
                self.assertNotIn("words", value)
                # The finally path executes after sending the error response.
                self.assertTrue(recognizer.capacity.acquire(timeout=1))
                self.assertTrue(recognizer.capacity.acquire(timeout=1))
                recognizer.capacity.release(); recognizer.capacity.release()
                self.assertTrue(np.all(samples == 0), "Inference failure left decoded audio uncleared")
                recognizer.fail = False
                status, value = send()
                self.assertEqual(status, 200)
                self.assertEqual(value["words"], [])
        finally:
            host.shutdown(); host.server_close(); thread.join()


if __name__ == "__main__":
    unittest.main(verbosity=2)
