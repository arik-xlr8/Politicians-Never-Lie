"""Generated silence tests validate transport/empty behavior, NOT physical audio."""
import concurrent.futures
import io
import http.client
import json
from pathlib import Path
import sys
import threading
import unittest
import urllib.error
import urllib.request
import wave

sys.path.insert(0, str(Path(__file__).resolve().parent))
from server import Recognizer, ThreadingHTTPServer, decode_wav, handler_for


def wav(seconds=1, rate=16000, width=2):
    stream = io.BytesIO()
    with wave.open(stream, "wb") as output:
        output.setnchannels(1); output.setsampwidth(width); output.setframerate(rate)
        output.writeframes(bytes(int(seconds * rate) * width))
    return stream.getvalue()


class ServiceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.recognizer = Recognizer()
        cls.server = ThreadingHTTPServer(("127.0.0.1", 0), handler_for(cls.recognizer))
        cls.server.daemon_threads = True
        cls.thread = threading.Thread(target=cls.server.serve_forever, daemon=True)
        cls.thread.start()
        cls.url = "http://127.0.0.1:" + str(cls.server.server_port)

    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown(); cls.server.server_close(); cls.thread.join()

    def send(self, body, **headers):
        request = urllib.request.Request(self.url + "/transcribe", body,
                                        {"Content-Type": "audio/wav", **headers})
        with urllib.request.urlopen(request, timeout=20) as response:
            return json.load(response)

    def test_health(self):
        with urllib.request.urlopen(self.url + "/health") as response:
            self.assertTrue(json.load(response)["ready"])

    def test_two_simultaneous_silent_peers(self):
        with concurrent.futures.ThreadPoolExecutor(2) as pool:
            responses = list(pool.map(self.send, [wav(1), wav(2)]))
        for response in responses:
            self.assertEqual(response["words"], [])
            self.assertTrue(response["confirmed"])
            self.assertEqual(response["language"], "tr")
        print("REAL ENGINE: simultaneous generated-silence responses", responses)

    def test_resample(self):
        self.assertEqual(len(decode_wav(wav(rate=48000))), 16000)

    def test_short_and_full_context_silence(self):
        for seconds in (.05, 17):
            self.assertEqual(self.send(wav(seconds))["words"], [])

    def test_reject_malformed(self):
        for data in (b"x" * 100, wav(width=1), wav(seconds=19)):
            with self.assertRaises(urllib.error.HTTPError) as error:
                self.send(data)
            self.assertEqual(error.exception.code, 400)

    def test_reject_oversized(self):
        # An oversized Content-Length must be rejected before reading its body.
        connection = http.client.HTTPConnection("127.0.0.1", self.server.server_port)
        try:
            connection.request("POST", "/transcribe", b"", {"Content-Type": "audio/wav", "Content-Length": "1800001"})
            self.assertEqual(connection.getresponse().status, 413)
        finally:
            connection.close()

    def test_reject_browser_origin(self):
        with self.assertRaises(urllib.error.HTTPError) as error:
            self.send(wav(), Origin="https://example.invalid")
        self.assertEqual(error.exception.code, 415)

    def test_bounded_queue(self):
        self.recognizer.capacity.acquire(); self.recognizer.capacity.acquire()
        try:
            with self.assertRaises(urllib.error.HTTPError) as error:
                self.send(wav())
            self.assertEqual(error.exception.code, 503)
        finally:
            self.recognizer.capacity.release(); self.recognizer.capacity.release()


if __name__ == "__main__":
    unittest.main(testRunner=unittest.TextTestRunner(stream=sys.stdout, verbosity=2))
