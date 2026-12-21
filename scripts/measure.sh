#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 - <<'PY'
import base64
import csv
import io
import json
import platform
import sqlite3
import time
import urllib.request
import uuid
from pathlib import Path

base = "http://127.0.0.1:5080"
fake = "http://127.0.0.1:5081"
operator = "Basic " + base64.b64encode(b"demo:local-demo").decode()

def request(path, body=None, headers=None, host=base):
    req = urllib.request.Request(
        host + path,
        data=json.dumps(body).encode() if body is not None else None,
        headers={"Content-Type": "application/json", "Authorization": operator, **(headers or {})},
    )
    start = time.perf_counter()
    with urllib.request.urlopen(req) as response:
        result = response.read()
    return result, 1000 * (time.perf_counter() - start)

def post(path, body, headers=None):
    raw, elapsed = request(path, body, headers)
    return json.loads(raw) if raw else {}, elapsed

def audit_count():
    with sqlite3.connect("file:.local/hub.db?mode=ro", uri=True) as db:
        return db.execute("SELECT COUNT(*) FROM AccessAuditEntries").fetchone()[0]

post("/api/sync", {})
event = {
    "eventId": str(uuid.uuid4()), "ticketId": 101,
    "category": "Service Request", "subcategory": "Onboarding",
}
headers = {"X-Webhook-Secret": "local-demo"}
before_tasks = json.loads(request("/api/v2/tickets/101/tasks", host=fake)[0])["tasks"]
result, webhook_ms = post("/api/webhook", event, headers)
duplicate, _ = post("/api/webhook", event, headers)
tasks = json.loads(request("/api/v2/tickets/101/tasks", host=fake)[0])["tasks"]
new_tasks = tasks[len(before_tasks):]
assert result["created"] == 3 and duplicate["created"] == 0
assert len(new_tasks) == 3 and {task["group_id"] for task in new_tasks} == {10, 20, 30}

roster = Path("fixtures/roster.csv").read_text()
before_audits = audit_count()
plan, _ = post("/api/access/preview", {"roster": roster})
applied, apply_ms = post("/api/access/apply", {"roster": roster, "approvalToken": plan["approvalToken"]})
audit_rows = audit_count() - before_audits
assert len(plan["changes"]) == applied["applied"] == audit_rows
post("/api/sync", {})

lines = [
    "# Results", "",
    f"Measured on {platform.platform()} ({platform.machine()}) using the local Freshservice fixture API and SQLite.", "",
    f"- Onboarding created {result['created']} routed tasks in {webhook_ms:.1f} ms; replay created {duplicate['created']}.",
    f"- Roster reconciliation previewed {len(plan['changes'])} agent changes, applied {applied['applied']} in {apply_ms:.1f} ms, and recorded {audit_rows} audit entries.",
]
for kind, label in [("sla", "SLA breaches"), ("aging", "Ticket aging"), ("response", "First response"),
                    ("changes", "Change calendar"), ("assets", "Asset inventory")]:
    data, elapsed = request(f"/api/reports/{kind}/csv")
    rows = list(csv.reader(io.StringIO(data.decode())))
    assert len(rows) >= 4, f"Expected report data for {kind}"
    count = len(rows) - 3
    noun = "row" if count == 1 else "rows"
    lines.append(f"- {label} CSV request: {elapsed:.1f} ms ({count} data {noun}).")
lines.extend(["", "Each timing measures an HTTP request, including application work and local response transfer.", ""])
Path("docs/results.md").write_text("\n".join(lines))
print("\n".join(lines))
PY
