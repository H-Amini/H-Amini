"""Run against real loopback HTTP endpoints. Requires Python 3.10+ and built .NET projects."""
import json
import os
import subprocess
import tempfile
from concurrent.futures import ThreadPoolExecutor
from contextlib import contextmanager
from pathlib import Path
from urllib.error import HTTPError
from urllib.request import Request, ProxyHandler, build_opener
from uuid import uuid4

ROOT = Path(__file__).resolve().parent


@contextmanager
def serve(project, assembly, cwd, environment="Development"):
    dll = ROOT / project / "bin" / "Debug" / "net10.0" / (assembly + ".dll")
    env = dict(os.environ, DOTNET_ENVIRONMENT=environment, ASPNETCORE_ENVIRONMENT=environment,
               Logging__EventLog__LogLevel__Default="None", Logging__LogLevel__Default="Warning",
               InboxDb=str(Path(cwd) / "test.db"))
    env["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information"
    process = subprocess.Popen(["dotnet", str(dll), "--urls", "http://127.0.0.1:0"],
                               cwd=cwd, env=env, stdout=subprocess.PIPE,
                               stderr=subprocess.STDOUT, text=True)
    try:
        for line in process.stdout:
            if "Now listening on:" in line:
                yield line.split("Now listening on:")[-1].strip()
                return
            print(line.rstrip())
        raise RuntimeError("Kestrel did not start")
    finally:
        if process.poll() is None:
            process.terminate()
        process.wait(timeout=10)
        process.stdout.close()


def call(base, path, payload=None, user=None):
    headers = {"Content-Type": "application/json"}
    if user:
        headers["X-Demo-User"] = user
    body = None if payload is None else json.dumps(payload).encode()
    try:
        with build_opener(ProxyHandler({})).open(Request(base + path, body, headers), timeout=12) as r:
            return r.status, json.load(r)
    except HTTPError as e:
        e.close()
        return e.code, None


def payments(tmp):
    event = {"eventId": str(uuid4()), "amountMinor": 1250, "currency": "USD"}
    with serve("payment-event-inbox", "Inbox", tmp) as base:
        assert call(base, "/events", dict(event, amountMinor=0))[0] == 400
        assert call(base, "/events", dict(event, currency="??"))[0] == 400
        assert call(base, "/outbox") == (200, [])
        with ThreadPoolExecutor(max_workers=8) as pool:
            codes = list(pool.map(lambda _: call(base, "/events", event)[0], range(12)))
        assert sorted(codes) == [200] * 11 + [201], codes
        assert call(base, "/events", dict(event, amountMinor=2400))[0] == 409
        assert call(base, "/events/" + event["eventId"]) == (200, event)
    with serve("payment-event-inbox", "Inbox", tmp) as base:
        assert call(base, "/events", event) == (200, event)
        assert call(base, "/outbox") == (200, [{"sequence": 1, "kind": "payment.recorded", "payment": event}])
    print("PASS  validation, concurrent retries, conflict, persistence and single outbox row")


def access(tmp):
    with serve("crm-access", "Crm", tmp) as base:
        assert call(base, "/contacts")[0] == 401
        assert call(base, "/contacts", user="unknown")[0] == 401
        for user, ids in [("north-agent", [1]), ("north-manager", [1, 2]), ("south-agent", [3])]:
            status, rows = call(base, "/contacts", user=user)
            assert status == 200 and [c["id"] for c in rows] == ids
            for i in [1, 2, 3, 999]:
                status, row = call(base, f"/contacts/{i}", user=user)
                assert status == (200 if i in ids else 404)
                if row:
                    assert set(row) == {"id", "company"}
    with serve("crm-access", "Crm", tmp, "Production") as base:
        assert call(base, "/contacts", user="north-manager")[0] == 401
    print("PASS  anonymous requests, tenant isolation, ownership, manager scope and production guard")


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as directory:
        payments(directory)
        access(directory)
