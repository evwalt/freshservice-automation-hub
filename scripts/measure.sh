#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 - <<'PY'
import json, time, platform, subprocess, urllib.request, uuid
from pathlib import Path
base="http://127.0.0.1:5080"
def request(path, body=None, headers=None, host=base):
    req=urllib.request.Request(host+path, data=json.dumps(body).encode() if body is not None else None,headers={"Content-Type":"application/json",**(headers or {})})
    start=time.perf_counter()
    with urllib.request.urlopen(req) as r: result=r.read()
    return result,1000*(time.perf_counter()-start)
def post(path,body,headers=None):
    raw,elapsed=request(path,body,headers);return json.loads(raw) if raw else {},elapsed
post("/api/sync",{})
ev={"eventId":str(uuid.uuid4()),"ticketId":101,"category":"Service Request","subcategory":"Onboarding"}
headers={"X-Webhook-Secret":"local-demo"}
out,ms=post("/api/webhook",ev,headers)
dupe,_=post("/api/webhook",ev,headers)
tasks=json.loads(request("/api/v2/tickets/101/tasks",host="http://127.0.0.1:5081")[0])["tasks"]
assert out["created"]==3 and dupe["created"]==0 and {t["group_id"] for t in tasks}=={10,20,30}
roster=Path("fixtures/roster.csv").read_text()
plan,_=post("/api/access/preview",{"roster":roster})
applied,ams=post("/api/access/apply",{"roster":roster,"approvalToken":plan["approvalToken"]})
assert len(plan["changes"])==applied["applied"]
post("/api/sync",{})
lines=["# Results","","Measured on "+platform.platform()+" ("+platform.machine()+").","",f"- Onboarding produced {out['created']} routed tasks in {ms:.1f} ms; duplicate event produced {dupe['created']}.",f"- Roster reconciliation previewed {len(plan['changes'])} agent changes and applied {applied['applied']} in {ams:.1f} ms."]
for name in ["sla","aging","response","changes","assets"]:
    data,elapsed=request(f"/api/reports/{name}/csv")
    lines.append(f"- {name.capitalize()} report CSV request: {elapsed:.1f} ms.")
lines.append("")
Path("docs/results.md").write_text("\n".join(lines))
print("\n".join(lines))
PY
