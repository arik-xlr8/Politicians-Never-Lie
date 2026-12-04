"""CONTROLLED test evaluator: synthetic scores, loopback only, never shipped."""
import json,sys
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
from pathlib import Path
log=Path(sys.argv[1])
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args): pass
    def do_POST(self):
        request=json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        if self.path=='/api/speech/warmup':
            result={'ready':True,'provider':'openai','model':'test-openai-model','criticalTimeoutSeconds':120,'worstPairSeconds':.01}
        elif self.path=='/api/speech/evaluate':
            identity=request['identity']
            with log.open('a') as f: f.write(json.dumps(identity)+'\n')
            axes=['communism','capitalism','liberalism','socialism','democrat','fascist']
            criteria=['argumentQuality','persuasiveness','concretePromises','politicalConsistency','clarity']
            result={'identity':identity,'isMock':False,'final':identity['final'],'provider':'openai','model':'test-openai-model',
                'qualityScores':dict.fromkeys(criteria,60),'ideologyScores':dict.fromkeys(axes,60),
                'ideologyReasons':dict.fromkeys(axes,'CONTROLLED TEST ONLY'),'speechEffectiveness':60,
                'summary':'CONTROLLED TEST ONLY','latencySeconds':.01,'inferenceSeconds':.01}
        else: self.send_error(404); return
        encoded=json.dumps(result).encode(); self.send_response(200)
        self.send_header('Content-Type','application/json'); self.send_header('Content-Length',str(len(encoded)))
        self.end_headers(); self.wfile.write(encoded)
ThreadingHTTPServer(('127.0.0.1',25172),Handler).serve_forever()
