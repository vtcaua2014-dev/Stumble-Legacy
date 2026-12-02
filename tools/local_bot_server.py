"""Local-only room and bot race simulator for Stumble Legacy development."""

from __future__ import annotations

from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import random
import re
import threading
import time
from urllib.parse import urlparse


HOST = "127.0.0.1"
PORT = 8765
ROOMS: dict[str, dict] = {}
LOCK = threading.RLock()
MAPS = {"Pista Giratória", "Montanha do Mel", "Arena das Plataformas"}


def room_snapshot(room: dict) -> dict:
    now = time.monotonic()
    players = []
    for participant in room["players"]:
        p = participant
        if room["started"] and not p["qualified"]:
            elapsed = max(0.0, now - room["started_at"])
            p["progress"] = min(1.0, p["speed"] * elapsed / room["duration"])
            p["qualified"] = p["progress"] >= 1.0
            if p["qualified"]:
                p["finish_order"] = room["next_finish"]
                room["next_finish"] += 1
        players.append({k: p[k] for k in ("name", "is_bot", "progress", "qualified", "finish_order")})
    return {
        "code": room["code"],
        "map": room["map"],
        "max_players": room["max_players"],
        "rounds": room["rounds"],
        "status": "racing" if room["started"] else "waiting",
        "players": players,
        "bots": sum(1 for p in players if p["is_bot"]),
        "qualified": sum(1 for p in players if p["qualified"]),
    }


class Handler(BaseHTTPRequestHandler):
    server_version = "StumbleLegacyLocal/0.1"

    def log_message(self, fmt: str, *args) -> None:
        print("[local-bot-server] " + fmt % args)

    def send_json(self, code: int, value: dict) -> None:
        data = json.dumps(value, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type")
        self.end_headers()
        self.wfile.write(data)

    def read_json(self) -> dict:
        length = int(self.headers.get("Content-Length", "0"))
        if length > 16384:
            raise ValueError("request too large")
        return json.loads(self.rfile.read(length) or b"{}")

    def do_OPTIONS(self) -> None:
        self.send_json(200, {"ok": True})

    def do_GET(self) -> None:
        path = urlparse(self.path).path.rstrip("/")
        if path == "/health":
            return self.send_json(200, {"ok": True, "server": self.server_version, "scope": "localhost only"})
        match = re.fullmatch(r"/rooms/(\d{6})", path)
        if match:
            with LOCK:
                room = ROOMS.get(match.group(1))
                if not room:
                    return self.send_json(404, {"error": "room not found"})
                return self.send_json(200, room_snapshot(room))
        self.send_json(404, {"error": "not found"})

    def do_POST(self) -> None:
        path = urlparse(self.path).path.rstrip("/")
        try:
            payload = self.read_json()
        except (ValueError, json.JSONDecodeError):
            return self.send_json(400, {"error": "invalid JSON"})

        if path == "/rooms":
            maximum = max(2, min(32, int(payload.get("max_players", 16))))
            rounds = max(1, min(3, int(payload.get("rounds", 3))))
            map_name = str(payload.get("map", "Pista Giratória"))
            if map_name not in MAPS:
                return self.send_json(400, {"error": "unknown map"})
            with LOCK:
                code = f"{random.SystemRandom().randint(0, 999999):06d}"
                while code in ROOMS:
                    code = f"{random.SystemRandom().randint(0, 999999):06d}"
                players = [{"name": "Você", "is_bot": False, "progress": 0.0, "qualified": False, "finish_order": 0, "speed": 0.70}]
                if payload.get("fill_bots", True):
                    rng = random.Random(int(code))
                    for i in range(maximum - 1):
                        players.append({"name": f"Bot {i + 1:02d}", "is_bot": True, "progress": 0.0, "qualified": False, "finish_order": 0, "speed": rng.uniform(0.62, 0.92)})
                room = {"code": code, "map": map_name, "max_players": maximum, "rounds": rounds, "players": players, "started": False, "started_at": 0.0, "duration": 18.0, "next_finish": 1}
                ROOMS[code] = room
                return self.send_json(201, room_snapshot(room))

        match = re.fullmatch(r"/rooms/(\d{6})/start", path)
        if match:
            with LOCK:
                room = ROOMS.get(match.group(1))
                if not room:
                    return self.send_json(404, {"error": "room not found"})
                room["started"] = True
                room["started_at"] = time.monotonic()
                room["next_finish"] = 1
                for player in room["players"]:
                    player["progress"] = 0.0
                    player["qualified"] = False
                    player["finish_order"] = 0
                return self.send_json(200, room_snapshot(room))
        self.send_json(404, {"error": "not found"})


if __name__ == "__main__":
    print(f"Stumble Legacy local bot simulator listening at http://{HOST}:{PORT}")
    print("Local development only. In-memory rooms reset when this process exits.")
    ThreadingHTTPServer((HOST, PORT), Handler).serve_forever()
