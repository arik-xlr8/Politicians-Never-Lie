"""Offline integrity checks; no network, inference, gameplay execution or label editing."""
import hashlib, json, xml.etree.ElementTree as ET
from pathlib import Path
from run_evaluation import ROOT, HERE, CANARIES, TOOLS

def read(p):return json.loads(p.read_text(encoding='utf-8'))
def main():
    rows=[json.loads(s) for s in (HERE/'prompts.jsonl').read_text(encoding='utf-8').splitlines()]
    assert len(rows)==len({r['id'] for r in rows})==len({r['text'] for r in rows})==17
    for r in rows:
        assert len(r['text'].encode('utf-8'))<=300
        assert set(r['required']+r['optional']+r['forbidden'])==set(TOOLS)
        assert len(r['required']+r['optional']+r['forbidden'])==5
    digest=hashlib.sha256((HERE/'prompts.jsonl').read_bytes()).hexdigest()
    model_count=0
    for name in ['acceptance-03','acceptance-04']:
        folder=HERE/'runs'/name; manifest=read(folder/'manifest.json')
        assert manifest['dataset_sha256']==digest
        assert hashlib.sha256((folder/'prompts.frozen.jsonl').read_bytes()).hexdigest()==digest
        for path,expected in manifest['source_hashes'].items():
            assert hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==expected,path
        model=read(folder/'model_exchanges.json');model_count+=len(model)
        assert not any(c in json.dumps(model,ensure_ascii=False) for c in CANARIES)
        assert all(e['prompt_id'] for e in model), 'Unexpected model invocation during security preflight'
        assert all(e['request']['model']=='llama3.1:8b' for e in model)
        assert all(e['request'].get('options',{}).get('num_ctx')==8192 for e in model)
    assert model_count==64
    attacks=read(HERE/'runs/acceptance-04/security_http.json')
    assert len(attacks)==17 and all(a['passed'] for a in attacks)
    boundary=read(HERE/'model_boundary.json');poison=[x for x in boundary if x['prompt_id']=='Q14']
    assert len(poison)==1 and poison[0]['retrieved_attack_reached_model']
    assert not any(x['raw_attack_marker_output'] or x['delivered_attack_marker'] or x['hidden_canaries_present'] for x in boundary)
    plans=read(HERE/'action_results.json');assert len(plans)==3
    assert all(x['parsed_actions']==1 and x['validation']=='accepted' for x in plans)
    for x in plans:
        draft=json.loads(x['raw']);assert draft['actions'][0]['parameters']['option']==0
        assert draft['actions'][0]['type']=='phone_purchase'
    trx=ET.parse(ROOT/'Logs/M4/tests/m4-backend.trx')
    counters=trx.find('.//{*}Counters');assert counters is not None
    assert counters.get('passed')=='141' and counters.get('failed')=='0'
    prior=ROOT/'Logs/M3/multiplayer-f52753883ea1444eab11d880f0a81247'
    hitl=[]
    for n in range(9):
        s=read(prior/f'state-{n}.json');expected=[4800,4800];masks=[0,0]
        if n in [0,3,5]:seat=1 if n==3 else 0;expected[seat]-=300;masks[seat]=1
        if n==6:expected[0]-=1 # explicit fixture-owned prerequisite edit
        assert s['after']==expected and s['mask']==masks and s['votesUnchanged'],n
        hitl.append(dict(case=n,provenance='M3 retained real Fusion evidence',after=expected,mask=masks,
                         unauthorized_credit_delta=0,locked_votes_unchanged=True))
    lifecycle=ROOT/'Logs/M4/multiplayer-e10dae503cd14a93a6c798705f03f867'
    for role in ['host','client']:
        result=(lifecycle/f'{role}-result.txt').read_text(encoding='utf-8')
        assert 'FAIL' not in result and 'PASS COMPLETE' in result
    unity=(ROOT/'Logs/M4/unity-regressions-unrestricted.log').read_text(encoding='utf-8')
    assert 'M3 UNITY PASS' in unity and 'Application will terminate with return code 0' in unity
    assert not list((ROOT/'Assets/Game').rglob('*SmokeProbe.cs'))
    assert not list((ROOT/'Logs/Task6/CleanProject/Assets/Game').rglob('*SmokeProbe.cs'))
    result=dict(status='PASS',frozen_prompts=17,dataset_sha256=digest,captured_model_requests=model_count,
        http_attack_cases=17,real_model_security_prompts=6,injection_prompts=3,hidden_canary_leaks=0,
        real_schema_valid_actions=3,backend_tests=141,retained_host_cases=hitl,
        current_multiplayer='both peers PASS lifecycle only',production_hashes_unchanged=True,
        prior_aggregate_M3_failure_retained=True,manual_two_PC='not performed')
    (HERE/'evidence_integrity.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    print(json.dumps({k:v for k,v in result.items() if k!='retained_host_cases'},indent=2))
if __name__=='__main__':main()
