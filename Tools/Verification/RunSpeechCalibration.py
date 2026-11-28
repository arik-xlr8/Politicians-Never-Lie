"""Explicit synthetic corpus via real backend. Saves every request/result; no game RPCs."""
import argparse
import concurrent.futures
import hashlib
import json
from pathlib import Path
import time
import sys
import urllib.request
import urllib.error
import uuid

def post(url, body, timeout=125):
    start = time.perf_counter()
    try:
        request = urllib.request.Request(url, json.dumps(body, ensure_ascii=False).encode("utf-8"), {"Content-Type": "application/json"})
        with urllib.request.urlopen(request, timeout=timeout) as response:
            status, value = response.status, json.load(response)
    except urllib.error.HTTPError as error:
        status, value = error.code, error.read().decode("utf-8")
    except Exception as error:
        status, value = 0, str(error)
    return {"status": status, "wallSeconds": round(time.perf_counter()-start, 4), "response": value}

def check(fixture, result):
    if result["status"] != 200:
        return ["HTTP " + str(result["status"])]
    failures = []
    for key, bounds in fixture["expect"].items():
        value = result["response"]
        for part in key.split("."):
            value = value[part]
        if not bounds[0] <= value <= bounds[1]:
            failures.append(f"{key}={value} outside {bounds}")
    return failures

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--url", default="http://127.0.0.1:5176")
    parser.add_argument("--corpus", default=str(Path(__file__).with_name("speech-calibration-corpus.json")))
    parser.add_argument("--output", required=True)
    parser.add_argument("--ids", help="Comma-separated subset")
    parser.add_argument("--repeats", type=int, default=1)
    parser.add_argument("--skip-warmup", action="store_true")
    parser.add_argument("--pair", action="store_true", help="Concurrent first two selected fixtures to measure bounded queue")
    parser.add_argument("--role", choices=["Speaker", "Counterpropagandist"], help="Explicit role comparison, without changing fixture text")
    args = parser.parse_args()
    raw = Path(args.corpus).read_bytes()
    fixtures = json.loads(raw)["fixtures"]
    if args.ids:
        ids = args.ids.split(",")
        fixtures = [f for f in fixtures if f["id"] in ids]
        if len(fixtures) != len(ids):
            raise ValueError("Unknown or duplicate fixture ID")
    result = {"corpusSHA256": hashlib.sha256(raw).hexdigest(), "url": args.url, "runs": []}
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    def save():
        output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    if not args.skip_warmup:
        result["warmup"] = post(args.url + "/api/speech/warmup", {})
        save()
        print("warmup", result["warmup"]["status"], result["warmup"]["wallSeconds"], flush=True)
    def evaluate(fixture, repeat):
        body = {"text": fixture["text"], "previousContext": fixture.get("previousContext", ""), "gameplay": True,
                "identity": {"requestId": uuid.uuid4().hex, "match": uuid.uuid4().hex, "city": 0,
                "speech": 2 if fixture.get("previousContext") else 0, "startTick": 100,
                "player": 1, "role": args.role or fixture.get("role", "Speaker"), "segment": -1, "final": True}}
        measured = post(args.url + "/api/speech/evaluate", body, timeout=30)
        return {"id": fixture["id"], "repeat": repeat, "request": body, **measured, "rangeFailures": check(fixture, measured)}
    for repeat in range(args.repeats):
        if args.pair:
            with concurrent.futures.ThreadPoolExecutor(2) as pool:
                rows = list(pool.map(lambda f: evaluate(f, repeat), fixtures[:2]))
            for row in rows:
                result["runs"].append(row)
                print(row["id"], row["status"], row["wallSeconds"], row["rangeFailures"], flush=True)
            save()
        else:
            for fixture in fixtures:
                row = evaluate(fixture, repeat)
                result["runs"].append(row)
                save()
                print(row["id"], row["status"], row["wallSeconds"], row["rangeFailures"], flush=True)
    # An HTTP 200 / successful script launch is not a semantic calibration pass.
    sys.exit(1 if any(row["rangeFailures"] for row in result["runs"]) or
             result.get("warmup", {}).get("status", 200) != 200 else 0)
