"""A stand-in for the payments and shipping services the Storefront sample calls (luna-resilience).

Serves POST /charges, GET /charges/{id} and GET /quotes/{postalCode}, and can be told how to
misbehave per route, so prove.sh can show the retries, timeouts and circuit breaker at work:

  POST /__control  {"route": "charges-get", "mode": "fail", "failures": 2, "status": 503}
                   modes: ok | fail (the next N calls answer `status`, then ok)
                          | down (every call answers `status`) | slow (wait `delay` seconds, then ok)
  GET  /__log      every call received, in order: [{"method": "GET", "path": "/charges/ch_1"}]
  POST /__reset    forget the log and every mode

Usage: python3 stub.py <port>
"""

import json
import sys
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

LOCK = threading.Lock()
LOG = []
MODES = {}
CHARGES = {}


def route_of(method, path):
    if path == "/charges" and method == "POST":
        return "charges-post"
    if path.startswith("/charges/") and method == "GET":
        return "charges-get"
    if path.startswith("/quotes/") and method == "GET":
        return "quotes"
    return None


class Handler(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *args):
        pass

    def body(self):
        length = int(self.headers.get("Content-Length") or 0)
        return json.loads(self.rfile.read(length) or b"{}") if length else {}

    def send(self, status, payload=None):
        data = json.dumps(payload).encode() if payload is not None else b""
        try:
            self.send_response(status)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(data)))
            self.end_headers()
            self.wfile.write(data)
        except (BrokenPipeError, ConnectionResetError):
            pass  # the caller gave up (a timeout): nothing to answer

    def control(self):
        if self.path == "/__control":
            setting = self.body()
            with LOCK:
                MODES[setting["route"]] = setting
            return self.send(204)
        if self.path == "/__reset":
            with LOCK:
                LOG.clear()
                MODES.clear()
            return self.send(204)
        return self.send(404)

    def misbehave(self, route):
        """Answers for the route's mode and returns True, or returns False to answer normally."""
        with LOCK:
            mode = MODES.get(route)
            if not mode or mode["mode"] == "ok":
                return False
            if mode["mode"] == "fail":
                if mode.get("failures", 0) <= 0:
                    return False
                mode["failures"] -= 1
                status = mode.get("status", 503)
            elif mode["mode"] == "down":
                status = mode.get("status", 500)
            else:
                status = None
                delay = mode.get("delay", 5)
        if status is not None:
            self.send(status, {"error": "stub failure"})
            return True
        time.sleep(delay)
        return False

    def handle_call(self, method):
        route = route_of(method, self.path)
        with LOCK:
            LOG.append({"method": method, "path": self.path, "at": time.time()})
        request = self.body() if method == "POST" else None
        if route is None:
            return self.send(404, {"error": "no such route"})
        if self.misbehave(route):
            return
        if route == "charges-post":
            with LOCK:
                charge_id = f"ch_{len(CHARGES) + 1}"
                CHARGES[charge_id] = request.get("amountCents", 0)
            return self.send(201, {"chargeId": charge_id, "status": "succeeded"})
        if route == "charges-get":
            charge_id = self.path.rsplit("/", 1)[1]
            return self.send(200, {"chargeId": charge_id, "status": "succeeded", "amountCents": CHARGES.get(charge_id, 0)})
        postal_code = self.path.rsplit("/", 1)[1]
        return self.send(200, {"postalCode": postal_code, "priceCents": 9900, "days": 2})

    def do_GET(self):
        if self.path == "/__log":
            with LOCK:
                return self.send(200, list(LOG))
        self.handle_call("GET")

    def do_POST(self):
        if self.path.startswith("/__"):
            return self.control()
        self.handle_call("POST")


if __name__ == "__main__":
    ThreadingHTTPServer(("127.0.0.1", int(sys.argv[1])), Handler).serve_forever()
