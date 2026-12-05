"""Desktop launcher: serves existing Checking assets on a private loopback URL."""
import json
import os
import sys
import secrets
import tempfile
import threading
from pathlib import Path
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlsplit
import tkinter as tk
from tkinter import filedialog, messagebox

KEYS = set("""checking-active-tab-main checking-language checking-theme checking-rows-per-page checking-report-reminder checking-search-history-v1 checking-material-requests-v1 checking-recent-materials-v2 checking-favorite-materials-v2 checking-workspace-v4 checking-columns-v2 sp_material_unit_conversions_v1""".split())

def save(path, data):
    fd, name = tempfile.mkstemp(dir=path.parent, suffix=".tmp")
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as f:
            json.dump(data, f, ensure_ascii=False, indent=2)
            f.flush()
            os.fsync(f.fileno())
        os.replace(name, path)
    finally:
        if os.path.exists(name):
            os.unlink(name)

def main():
    root = tk.Tk()
    root.withdraw()
    try:
        cloud = os.environ.get("OneDriveCommercial")
        if not cloud or not Path(cloud).is_dir():
            raise RuntimeError("Không tìm thấy OneDrive doanh nghiệp. Hãy đăng nhập OneDrive công ty.")
        base = Path(sys.executable if getattr(sys, "frozen", False) else __file__).resolve().parent
        source = base
        if not (source / "Checking.html").is_file():
            chosen = filedialog.askdirectory(title="Chọn thư mục chứa Checking.html và dữ liệu SAP")
            if not chosen:
                return
            source = Path(chosen)
        if not (source / "Checking.html").is_file():
            raise RuntimeError("Không tìm thấy Checking.html.")
        folder = Path(cloud) / "Warehouse_Data" / "Checking"
        folder.mkdir(parents=True, exist_ok=True)
        path = folder / "Data.json"
        lock = threading.Lock()
        if not path.exists():
            save(path, {"version": 1, "storage": {}})
        def read():
            obj = json.loads(path.read_text(encoding="utf-8"))
            if obj.get("version") != 1 or not isinstance(obj.get("storage"), dict):
                raise ValueError("Invalid data schema")
            return obj
        read()
        token = secrets.token_urlsafe(32)
        bridge = (Path(__file__).resolve().parent / "checking_bridge.js").read_text(encoding="utf-8")
        bridge = bridge.replace("__CHECKING_TOKEN__", token)
        class Handler(SimpleHTTPRequestHandler):
            def __init__(self, *args, **kwargs):
                super().__init__(*args, directory=str(source), **kwargs)
            def valid(self):
                return self.headers.get("Host") == "127.0.0.1:" + str(self.server.server_port)
            def reply(self, code, obj):
                payload = json.dumps(obj, ensure_ascii=False).encode()
                self.send_response(code)
                self.send_header("Content-Type", "application/json; charset=utf-8")
                self.send_header("Cache-Control", "no-store")
                self.send_header("Content-Length", str(len(payload)))
                self.end_headers()
                self.wfile.write(payload)
            def list_directory(self, path):
                self.send_error(403)
            def do_GET(self):
                if not self.valid():
                    return self.send_error(403)
                p = urlsplit(self.path).path
                if p == "/__checking_bridge.js":
                    payload = bridge.encode()
                    self.send_response(200)
                    self.send_header("Content-Type", "application/javascript; charset=utf-8")
                    self.send_header("Cache-Control", "no-store")
                    self.end_headers()
                    self.wfile.write(payload)
                elif p == "/__checking_data":
                    if self.headers.get("X-Checking-Token") != token:
                        return self.send_error(403)
                    try:
                        with lock:
                            self.reply(200, read()["storage"])
                    except Exception:
                        self.reply(500, {"error": "Không đọc được dữ liệu"})
                elif p == "/Checking.html":
                    html = (source / "Checking.html").read_text(encoding="utf-8-sig")
                    import re
                    html, count = re.subn(r"(<head\b[^>]*>)", r'\1<script src="/__checking_bridge.js"></script>', html, count=1, flags=re.I)
                    if not count:
                        return self.send_error(500)
                    self.send_response(200)
                    self.send_header("Content-Type", "text/html; charset=utf-8")
                    self.send_header("Cache-Control", "no-store")
                    self.end_headers()
                    self.wfile.write(html.encode())
                else:
                    super().do_GET()
            def do_POST(self):
                if not self.valid() or self.path != "/__checking_data" or self.headers.get("X-Checking-Token") != token:
                    return self.send_error(403)
                try:
                    size = int(self.headers.get("Content-Length", "0"))
                    if not 0 < size <= 8_000_000:
                        return self.send_error(413)
                    obj = json.loads(self.rfile.read(size))
                    key, value = obj["key"], obj["value"]
                    if key not in KEYS or (value is not None and not isinstance(value, str)):
                        return self.send_error(400)
                    with lock:
                        data = read()
                        if value is None:
                            data["storage"].pop(key, None)
                        else:
                            data["storage"][key] = value
                        save(path, data)
                    self.reply(200, {"ok": True})
                except Exception:
                    self.reply(500, {"error": "Không lưu được dữ liệu"})
        import webview
        server = ThreadingHTTPServer(("127.0.0.1", 0), Handler)
        threading.Thread(target=server.serve_forever, daemon=True).start()
        root.destroy()
        webview.create_window("Checking - Warehouse", f"http://127.0.0.1:{server.server_port}/Checking.html", width=1350, height=850)
        try:
            webview.start(gui="edgechromium")
        finally:
            server.shutdown()
            server.server_close()
    except Exception as exc:
        messagebox.showerror("Checking", str(exc))

if __name__ == "__main__":
    main()
