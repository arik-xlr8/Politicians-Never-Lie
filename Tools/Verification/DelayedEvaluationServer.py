"""Fault injection ONLY: readiness succeeds, scoring never arrives before 120s. No invented scores."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import time

class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        self.rfile.read(int(self.headers.get("Content-Length", 0)))
        if self.path.endswith("/warmup"):
            body = {"ready": True, "model": "llama3.1:8b", "criticalTimeoutSeconds": 120, "worstPairSeconds": 1}
        else:
            time.sleep(123)
            body = {"error": "TEST delayed response - no scoring values"}
        data = json.dumps(body).encode()
        try:
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(data)))
            self.end_headers()
            self.wfile.write(data)
        except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError):
            pass

if __name__ == "__main__":
    print("TEST ONLY delayed evaluator on loopback 5169", flush=True)
    ThreadingHTTPServer(("127.0.0.1", 5169), Handler).serve_forever()
