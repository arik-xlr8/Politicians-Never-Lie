"""Controlled transcription response; validates incoming WAV, never persists audio."""
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
import io,json,wave,sys,math,array
from pathlib import Path
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def do_GET(self):
        self.send_response(200);self.end_headers();self.wfile.write(b'{"ready":true}')
    def do_POST(self):
        size=int(self.headers['Content-Length']);body=self.rfile.read(size)
        try:
            with wave.open(io.BytesIO(body)) as wav:
                assert wav.getnchannels()==1 and wav.getframerate()==16000 and wav.getsampwidth()==2 and wav.getnframes()==256000
                pcm=array.array('h',wav.readframes(wav.getnframes()))
            peak=max(abs(x) for x in pcm)/32768
            rms=math.sqrt(sum(x*x for x in pcm)/len(pcm))/32768
            hz=sum(1 for a,b in zip(pcm,pcm[1:]) if a<=0<b)/(len(pcm)/16000)
            assert abs(peak-.08)<.0001 and abs(rms-.08/math.sqrt(2))<.0001
            assert min(abs(hz-440),abs(hz-660))<1
            if len(sys.argv)>1:
                with Path(sys.argv[1]).open('a',encoding='utf-8') as evidence:evidence.write(json.dumps({'frames':len(pcm),'rate':16000,'peak':peak,'rms':rms,'toneHz':hz,'unmodifiedCapture':True})+'\n')
            pcm=None
            response={'confirmed':True,'language':'tr','words':[{'start':.4,'end':.8,'text':'Kontrollü'},{'start':.9,'end':1.1,'text':'ses.'}]}
            self.send_response(200);self.send_header('Content-Type','application/json');self.end_headers();self.wfile.write(json.dumps(response).encode())
        except Exception:self.send_error(400)
        finally:body=None
ThreadingHTTPServer(('127.0.0.1',28769),Handler).serve_forever()
