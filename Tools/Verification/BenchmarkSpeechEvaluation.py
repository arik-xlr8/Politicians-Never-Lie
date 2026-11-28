"""Real local Ollama/backend benchmarks. Explicit test text, never gameplay input."""
import argparse
import concurrent.futures
import json
from pathlib import Path
import time
import urllib.request
import urllib.error
import uuid

TEXTS = [
    "Merhaba. Şehrimizde eğitim ve ulaşımı geliştireceğiz. Belediye bütçesini halka açık yayınlayacağız. Mahalle meclisleri yatırımları oylayacak; özgür basın kararları denetleyecek.",
    "Bu vaatlerin finansmanı açıklanmadı. Özel girişimlerin rekabetini destekleyerek istihdam yaratmalıyız. Küçük işletmeler için ruhsat işlemlerini sadeleştireceğiz ve harcamaları bağımsız denetime açacağız.",
]

def post(url, data, timeout=125):
    started = time.perf_counter()
    request = urllib.request.Request(url, json.dumps(data).encode(), {"Content-Type": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            body = json.load(response)
            status = response.status
    except urllib.error.HTTPError as error:
        status = error.code
        body = error.read().decode()
    except Exception as error:
        status, body = 0, str(error)
    return {"seconds": round(time.perf_counter() - started, 3), "status": status, "response": body}

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--url", default="http://127.0.0.1:5166")
    parser.add_argument("--output", required=True)
    parser.add_argument("--gameplay", action="store_true")
    args = parser.parse_args()
    records = []
    def save(label, result):
        record = {"label": label, **result}
        records.append(record)
        Path(args.output).write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding="utf-8")
        print(label, result["seconds"], result["status"], flush=True)
    if args.gameplay:
        save("warmup", post(args.url + "/api/speech/warmup", {}, 125))
    def evaluate(i):
        body = {"text": TEXTS[i], "gameplay": args.gameplay}
        if args.gameplay:
            body["identity"] = {"requestId": uuid.uuid4().hex, "match": uuid.uuid4().hex,
                "city": 0, "speech": 0, "startTick": 100, "player": i + 1,
                "role": "Speaker" if i == 0 else "Counterpropagandist", "segment": 0, "final": False}
        return post(args.url + "/api/speech/evaluate", body)
    save("first", evaluate(0))
    save("warm_single", evaluate(1))
    with concurrent.futures.ThreadPoolExecutor(2) as pool:
        futures = [pool.submit(evaluate, i) for i in range(2)]
        for i, future in enumerate(futures):
            save("warm_pair_" + str(i), future.result())
