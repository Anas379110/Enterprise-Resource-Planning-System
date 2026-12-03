"""Latency benchmark for GET /api/v1/reporting/dashboard. Prints JSON: p50, p95, mean in ms."""
import json, statistics, sys, time, urllib.request

base, email, password, n = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])

def call(path, data=None, token=None):
    req = urllib.request.Request(base + path, data=json.dumps(data).encode() if data else None,
                                 headers={"Content-Type": "application/json", **({"Authorization": "Bearer " + token} if token else {})})
    with urllib.request.urlopen(req, timeout=30) as r:
        return r.read()

token = json.loads(call("/api/v1/auth/login", {"email": email, "password": password}))["token"]
for _ in range(30):
    call("/api/v1/reporting/dashboard", token=token)
times = []
for _ in range(n):
    t = time.perf_counter()
    call("/api/v1/reporting/dashboard", token=token)
    times.append((time.perf_counter() - t) * 1000)
times.sort()
print(json.dumps({"requests": n, "p50_ms": round(times[n // 2], 2), "p95_ms": round(times[int(n * 0.95)], 2), "mean_ms": round(statistics.mean(times), 2)}))
