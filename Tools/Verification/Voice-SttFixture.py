"""Controlled transcription response; validates incoming WAV, never persists audio."""
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
import io,json,wave
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def do_GET(self):
        self.send_response(200);self.end_headers();self.wfile.write(b'{"ready":true}')
    def do_POST(self):
        size=int(self.headers['Content-Length']);body=self.rfile.read(size)
        try:
            with wave.open(io.BytesIO(body)) as wav:assert wav.getnchannels()==1 and wav.getframerate()==16000 and wav.getsampwidth()==2 and wav.getnframes()>0
            response={'confirmed':True,'language':'tr','words':[{'start':.4,'end':.8,'text':'Kontrollü'},{'start':.9,'end':1.1,'text':'ses.'}]}
            self.send_response(200);self.send_header('Content-Type','application/json');self.end_headers();self.wfile.write(json.dumps(response).encode())
        except Exception:self.send_error(400)
        finally:body=None
ThreadingHTTPServer(('127.0.0.1',28769),Handler).serve_forever()
