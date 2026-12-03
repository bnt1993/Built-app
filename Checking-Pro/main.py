import os, sys, json, hashlib, tempfile, threading, subprocess, math
from pathlib import Path
from datetime import datetime, timezone
from flask import Flask, request, jsonify, Response, send_file, abort
from werkzeug.serving import make_server
import webview

ROOT = Path(getattr(sys, "_MEIPASS", Path(__file__).resolve().parent.parent))
HOME = Path(os.environ.get("LOCALAPPDATA", str(Path.home()))) / "CheckingPro"
HOME.mkdir(parents=True, exist_ok=True)
BOOT = HOME / "connection.json"
TOTAL = (Path(sys.executable).resolve().parent if getattr(sys, 'frozen', False) else ROOT) / 'Request_Total.json'
def identity():
    return subprocess.check_output(["whoami"], text=True, creationflags=getattr(subprocess,"CREATE_NO_WINDOW",0)).strip().lower()
USER = identity()
KEY = hashlib.sha256(USER.encode()).hexdigest()
def read(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))
def write(path, data):
    path = Path(path)
    fd, tmp = tempfile.mkstemp(dir=path.parent, suffix=".tmp")
    try:
        with os.fdopen(fd,"w",encoding="utf-8") as f:
            json.dump(data,f,ensure_ascii=False)
            f.flush()
            os.fsync(f.fileno())
        os.replace(tmp,path)
    finally:
        if os.path.exists(tmp): os.unlink(tmp)
def config():
    return read(read(BOOT)["config"])
def admin(c):
    return USER in [x.lower() for x in c.get("admins",[])]
def priced(c):
    return admin(c) or USER in [x.lower() for x in c.get("price_users",[])]
def own(c):
    return Path(c["requests_dir"]) / (KEY+".json")
app=Flask(__name__)
lock=threading.Lock()
TOKEN=os.urandom(24).hex()
@app.before_request
def guard():
    if request.host != "127.0.0.1:"+str(PORT): abort(403)
    if request.method=="POST" and request.headers.get("X-Checking-Token")!=TOKEN: abort(403)
@app.errorhandler(Exception)
def error(e):
    from werkzeug.exceptions import HTTPException
    return jsonify(error=str(e)), e.code if isinstance(e,HTTPException) else 503
@app.get("/")
def index():
    c=config()
    if admin(c):
        try:
            refresh_total(c)
        except Exception:
            app.logger.exception("Request_Total refresh failed")
    html=(ROOT/"Checking.html").read_text(encoding="utf-8")
    # Seed the existing request storage before the original scripts initialize.
    rows=read(own(c)).get("rows",[]) if own(c).exists() else []
    seed=json.dumps(rows,ensure_ascii=True).replace("<",r"\u003c")
    js="""<script>
    const requestKey='checking-material-requests-v1';
    localStorage.setItem(requestKey,JSON.stringify(SEED));
    const originalSet=Storage.prototype.setItem;
    Storage.prototype.setItem=function(k,v){
      if(this===localStorage && k===requestKey){
        const x=new XMLHttpRequest();
        x.open('POST','/api/requests',false);
        x.setRequestHeader('Content-Type','application/json');
        x.setRequestHeader('X-Checking-Token','TOKEN');
        try{x.send(v);if(x.status!==200)throw Error(x.responseText);}
        catch(e){alert('Không lưu được yêu cầu lên ổ mạng. Vui lòng tải lại và thử lại.');throw e;}
      }
      return originalSet.call(this,k,v);
    };
    </script>""".replace("SEED",seed).replace("TOKEN",TOKEN)
    html=html.replace("<head>","<head>"+js,1)
    html=html.replace("</body>",'<a href="/admin" style="position:fixed;bottom:8px;right:8px;z-index:9999;background:#2563eb;color:white;padding:8px;border-radius:8px">Quản trị / Kết nối</a></body>')
    return Response(html,mimetype="text/html")
@app.get("/<name>.js")
def source(name):
    c=config()
    if name=="HistoryWorker":
        return send_file(ROOT/"HistoryWorker.js")
    if name not in ("data","History","Amount","Database"): abort(404)
    # Non-price users must receive independently prepared, ACL-protected redacted feeds.
    sources=c["sources"] if priced(c) else c["public_sources"]
    p=sources.get(name)
    if not p: abort(403)
    return send_file(Path(p),mimetype="application/javascript",conditional=True)
@app.get("/Material/<path:name>")
def material(name):
    from flask import send_from_directory
    return send_from_directory(config()["images"],name,conditional=True)
@app.post("/api/requests")
def save_requests():
    c=config()
    rows=request.get_json()
    if not isinstance(rows,list) or len(rows)>500: abort(400)
    for row in rows:
        if not isinstance(row,dict) or not isinstance(row.get("sap"),str) or not row["sap"].strip(): abort(400)
        q=float(row.get("qty",0))
        if not math.isfinite(q) or q<=0: abort(400)
    with lock: write(own(c),{"user":USER,"rows":rows})
    return jsonify(ok=True)
def refresh_total(c):
    if not admin(c):
        raise PermissionError("Admin only")
    rows, errors = [], []
    folder = Path(c["requests_dir"])
    with lock:
        for p in sorted(folder.iterdir()):
            if p.suffix.lower() != ".json" or len(p.stem) != 64 or any(ch not in "0123456789abcdef" for ch in p.stem):
                continue
            try:
                d = read(p)
                if not isinstance(d["user"], str) or not isinstance(d["rows"], list):
                    raise ValueError("Invalid request file")
                batch = [dict(r, windows_user=d["user"]) for r in d["rows"]]
                rows.extend(batch)
            except Exception:
                errors.append(p.name)
        result = {"schema_version": 1, "updated_at": datetime.now(timezone.utc).isoformat(),
                  "total": len(rows), "rows": rows, "errors": errors, "complete": not errors}
        if not errors:
            write(TOTAL, result)
        result["exported"] = not errors
        return result

@app.get("/api/all")
def all_requests():
    c = config()
    if not admin(c): abort(403)
    return jsonify(refresh_total(c))

@app.route("/api/config",methods=["GET","POST"])
def settings():
    c=config()
    if not admin(c): abort(403)
    if request.method=="POST":
        new=request.get_json()
        if USER not in [x.lower() for x in new.get("admins",[])]: abort(400)
        write(read(BOOT)["config"],new)
        c=new
    return jsonify(c)
@app.get("/admin")
def admin_page():
    return Response((ROOT/"Checking-Pro"/"admin.html").read_text(encoding="utf-8").replace("__TOKEN__",TOKEN),mimetype="text/html")
@app.post("/api/connect")
def connect():
    p=Path(request.get_json()["path"])
    if not p.is_absolute(): abort(400)
    read(p)
    write(BOOT,{"config":str(p)})
    return jsonify(ok=True)
@app.get("/api/status")
def status():
    try:
        c=config()
        return jsonify(user=USER,admin=admin(c),connected=True)
    except Exception:
        return jsonify(user=USER,admin=False,connected=False)
if __name__=="__main__":
    server=make_server("127.0.0.1",0,app,threaded=True)
    PORT=server.server_port
    threading.Thread(target=server.serve_forever,daemon=True).start()
    webview.create_window("Checking Pro",f"http://127.0.0.1:{PORT}/"+("" if BOOT.exists() else "admin"),width=1400,height=900)
    webview.start()
    server.shutdown()
