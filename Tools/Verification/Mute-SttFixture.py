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
                assert wav.getnchannels()==1 and wav.getframerate()==16000 and wav.getsampwidth()==2 and 1000<wav.getnframes()<=256000
                pcm=array.array('h',wav.readframes(wav.getnframes()))
            peak=max(abs(x) for x in pcm)/32768
            rms=math.sqrt(sum(x*x for x in pcm)/len(pcm))/32768
            hz=sum(1 for a,b in zip(pcm,pcm[1:]) if a<=0<b)/(len(pcm)/16000)
            assert abs(peak-.08)<.0001 and .01<rms<.057
            silent=sum(1 for i in range(0,len(pcm)-160,160) if max(abs(x) for x in pcm[i:i+160])==0)/100
            assert silent>1.5
            assert hz>100
            if len(sys.argv)>1:
                with Path(sys.argv[1]).open('a',encoding='utf-8') as evidence:evidence.write(json.dumps({'frames':len(pcm),'rate':16000,'peak':peak,'rms':rms,'toneHz':hz,'mutedSeconds':silent,'mutedRangesZeroed':True})+'\n')
            first=next(i for i,x in enumerate(pcm) if x)/16000
            pcm=None
            response={'confirmed':True,'language':'tr','words':[{'start':first+.4,'end':first+.8,'text':'Kontrollü'},{'start':first+.9,'end':first+1.1,'text':'ses.'}]}
            self.send_response(200);self.send_header('Content-Type','application/json');self.end_headers();self.wfile.write(json.dumps(response).encode())
        except Exception:self.send_error(400)
        finally:body=None
ThreadingHTTPServer(('127.0.0.1',28769),Handler).serve_forever()
