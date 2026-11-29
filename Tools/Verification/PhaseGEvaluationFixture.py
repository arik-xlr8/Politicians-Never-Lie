"""TEST ONLY loopback evaluator: logs synthetic requests, never invokes Ollama."""
import argparse
import json
from pathlib import Path
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import threading

parser = argparse.ArgumentParser()
parser.add_argument('--output', required=True)
parser.add_argument('--port', type=int, default=5173)
args = parser.parse_args()
lock = threading.Lock()

class Handler(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def do_POST(self):
        request = json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        with lock:
            with Path(args.output).open('a', encoding='utf-8') as log:
                log.write(json.dumps(request, ensure_ascii=False) + '\n')
        if self.path.endswith('/warmup'):
            response = dict(ready=True, model='llama3.1:8b', criticalTimeoutSeconds=120, worstPairSeconds=1)
        else:
            identity = request['identity']
            response = dict(identity=identity, final=identity['final'], isMock=False, model='llama3.1:8b',
                speechEffectiveness=75, latencySeconds=0.01, inferenceSeconds=0.01,
                qualityScores={k:75 for k in ['argumentQuality','persuasiveness','concretePromises','politicalConsistency','clarity']},
                ideologyScores={k:75 for k in ['communism','capitalism','liberalism','socialism','democrat','fascist']},
                ideologyReasons={k:'SYNTHETIC TRANSPORT FIXTURE: '+k for k in ['communism','capitalism','liberalism','socialism','democrat','fascist']},
                summary='SYNTHETIC TRANSPORT FIXTURE — NOT REAL OLLAMA SCORING')
        data = json.dumps(response, ensure_ascii=False).encode('utf-8')
        self.send_response(200); self.send_header('Content-Type','application/json'); self.send_header('Content-Length',str(len(data)))
        self.end_headers(); self.wfile.write(data)

print('TEST ONLY evaluator on loopback', args.port, flush=True)
ThreadingHTTPServer(('127.0.0.1', args.port), Handler).serve_forever()
