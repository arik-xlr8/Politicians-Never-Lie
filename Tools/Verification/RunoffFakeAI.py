"""Controlled local HTTP fixture, never production scoring. No Ollama calls."""
import json, sys, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

output = Path(sys.argv[1])
class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args): pass
    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        identity = body['identity']
        city, speech = identity['city'], identity['speech']
        with output.open('a') as f: f.write(json.dumps({'city': city, 'speech': speech, 'player': identity['player'], 'final': identity['final'], 'text': body['text']})+'\n')
        if city == 3 and speech == 0: time.sleep(3) # simulated Host watchdog must beat this response
        q = (80 if speech == 0 else 40) if city == 1 else 60
        axes = ['communism','capitalism','liberalism','socialism','democrat','fascist']
        criteria = ['argumentQuality','persuasiveness','concretePromises','politicalConsistency','clarity']
        result = {'identity': identity, 'isMock': False, 'final': True, 'model': 'llama3.1:8b',
            'qualityScores': dict.fromkeys(criteria,q), 'ideologyScores': dict.fromkeys(axes,q),
            'ideologyReasons': dict.fromkeys(axes,'CONTROLLED TEST'), 'speechEffectiveness':q,
            'summary':'CONTROLLED TEST', 'latencySeconds':0.01, 'inferenceSeconds':0.01}
        if city == 3 and speech == 1: result['qualityScores']['clarity'] = 'malformed'
        encoded = json.dumps(result).encode()
        try:
            self.send_response(200); self.send_header('Content-Type','application/json'); self.send_header('Content-Length',str(len(encoded))); self.end_headers(); self.wfile.write(encoded)
        except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError): pass
ThreadingHTTPServer(('127.0.0.1',5167),Handler).serve_forever()
