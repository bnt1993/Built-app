import os, sys, json, hashlib, tempfile, threading, subprocess, math, time
from pathlib import Path
from datetime import datetime, timezone
import traceback
from flask import Flask, request, jsonify, Response, send_file, abort, redirect, url_for
from werkzeug.serving import make_server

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
    return connection_config(read(BOOT)["config"])

def connection_config(path):
    settings = read(path)
    if not isinstance(settings, dict) or not isinstance(settings.get("requests_dir"), str) or not settings["requests_dir"].strip():
        raise ValueError("File cấu hình kho cần có đường dẫn requests_dir.")
    return settings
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
    try:
        c = config()
    except (OSError, TypeError, ValueError, KeyError):
        return redirect(url_for("admin_page"))
    if admin(c):
        try:
            refresh_total(c)
        except Exception:
            app.logger.exception("Request_Total refresh failed")
    html=(ROOT/"Checking.html").read_text(encoding="utf-8")
    # Seed the existing request storage before the original scripts initialize.
    rows=own_rows(c)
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
    if admin(c): html=html.replace("</body>",'<a href="/admin" style="position:fixed;bottom:8px;right:8px;z-index:9999;background:#2563eb;color:white;padding:8px;border-radius:8px">Quản trị / Kết nối</a></body>')
    if admin(c):
        html=html.replace("</body>", '<a href="/reports" style="position:fixed;bottom:48px;right:8px;z-index:9999;background:#2563eb;color:white;padding:8px;border-radius:8px">Nhập báo cáo</a></body>')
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
    with lock:
        old = {r.get("id"):r for r in own_rows(c)}
        ids=set()
        for row in rows:
            rid=row.get("id")
            if not isinstance(rid,str) or not rid or rid in ids: abort(400)
            ids.add(rid)
            prior=old.get(rid)
            if prior and prior["status"]!="Pending":
                if any(row.get(k)!=prior.get(k) for k in ("sap","qty","unit","requester")): abort(409,"Request already processed")
            row["status"]=prior["status"] if prior else "Pending"
        if any(r["status"]!="Pending" and rid not in ids for rid,r in old.items()): abort(409,"Request already processed")
        write(own(c),{"user":USER,"rows":rows})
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
                states = decisions(c,d["user"])
                batch = [dict(r, windows_user=d["user"], status=states.get(r.get("id"),{}).get("status","Pending")) for r in d["rows"]]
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
    try:
        connection_config(p)
    except (OSError, ValueError) as exc:
        abort(400, f"Không đọc được cấu hình kho: {exc}")
    write(BOOT,{"config":str(p)})
    return jsonify(ok=True)
@app.get("/api/status")
def status():
    try:
        c=config()
        return jsonify(user=USER,admin=admin(c),connected=True)
    except Exception:
        return jsonify(user=USER,admin=False,connected=False)

REPORT_FIELDS = {
    "Optimain": ["Week","Date","Shift","SAP No","Name","MPN No","Qty","Unit","Net Price","Receiver","BM No.","Location","COST CENTER","Delivery by","Amount","Remark"],
    "WH": ["Week","Date","Shift","SAP No","Name","MPN No","Qty","Unit","Receiver","Remarks","Delivery by","Location","COST CENTER"]
}
def report_path(kind):
    if kind not in REPORT_FIELDS: abort(404)
    return TOTAL.parent / (kind + ".json")
def report_rows(kind):
    p = report_path(kind)
    return read(p)["rows"] if p.exists() else []
def request_id(row):
    return hashlib.sha256(json.dumps([row.get("windows_user"), row.get("id")], ensure_ascii=False).encode()).hexdigest()
def status_path(c, user):
    return Path(c["requests_dir"]) / "Status" / (hashlib.sha256(user.lower().encode()).hexdigest()+".json")
def decisions(c, user):
    p = status_path(c, user)
    return read(p) if p.exists() else {}
def own_rows(c):
    rows = read(own(c)).get("rows",[]) if own(c).exists() else []
    states = decisions(c, USER)
    return [dict(r, status=states.get(r.get("id"),{}).get("status","Pending")) for r in rows]
@app.get("/api/my-requests")
def my_requests():
    return jsonify(own_rows(config()))
def set_status(c, source, status, note=""):
    p = status_path(c, source["windows_user"])
    p.parent.mkdir(exist_ok=True)
    d = decisions(c, source["windows_user"])
    d[source["id"]] = {"status":status,"note":note,"by":USER,"at":datetime.now(timezone.utc).isoformat()}
    write(p,d)
@app.post("/api/reject-request")
def reject_request():
    c=config()
    if not admin(c): abort(403)
    payload=request.get_json()
    snap=refresh_total(c)
    if not snap["complete"]: abort(503)
    source=next((r for r in snap["rows"] if request_id(r)==payload.get("request_id") and r["status"]=="Pending"),None)
    if source is None: abort(409)
    with lock:
        if decisions(c,source["windows_user"]).get(source["id"]): abort(409)
        set_status(c,source,"Rejected",str(payload.get("note","")))
    return jsonify(ok=True)

@app.get("/reports")
def reports_page():
    if not admin(config()): abort(403)
    return Response((ROOT/"Checking-Pro"/"reports.html").read_text(encoding="utf-8").replace("__TOKEN__",TOKEN),mimetype="text/html")
@app.get("/api/report-requests")
def report_requests():
    c = config()
    if not admin(c): abort(403)
    snapshot = refresh_total(c)
    if not snapshot["complete"]: abort(503, "Request source incomplete")
    done = {r.get("request_id") for r in report_rows("Optimain")}
    return jsonify([dict(r, request_id=request_id(r)) for r in snapshot["rows"] if request_id(r) not in done and r["status"]=="Pending"])
@app.route("/api/reports/<kind>", methods=["GET","POST"])
def reports_api(kind):
    c = config()
    if not admin(c): abort(403)
    p = report_path(kind)
    if request.method == "GET":
        return jsonify(report_rows(kind))
    payload = request.get_json()
    if not isinstance(payload, dict): abort(400)
    source_id = payload.get("request_id")
    if kind == "Optimain":
        snapshot = refresh_total(c)
        if not snapshot["complete"]: abort(503)
        source = next((r for r in snapshot["rows"] if request_id(r)==source_id and r["status"]=="Pending"), None)
        if source is None: abort(409, "Request changed or missing")
    row = {k: payload.get(k, "") for k in REPORT_FIELDS[kind]}
    try:
        date = datetime.strptime(row["Date"], "%Y-%m-%d").date()
        qty = float(row["Qty"])
        if not math.isfinite(qty) or qty <= 0 or not str(row["SAP No"]).strip() or not str(row["Receiver"]).strip(): raise ValueError()
        if row["Shift"] not in ("1","2","3"): raise ValueError()
        iso = date.isocalendar()
        row["Week"] = f"{iso.week}/{iso.year}"
        row["Qty"] = qty
        if kind == "Optimain":
            if str(row["SAP No"]) != str(source.get("sap")) or qty > float(source["qty"]): raise ValueError()
            price = row["Net Price"]
            if price != "":
                price = float(price)
                if not math.isfinite(price) or price < 0: raise ValueError()
                row["Net Price"] = price
                row["Amount"] = round(price * qty, 2)
            else: row["Amount"] = ""
    except (ValueError, TypeError, KeyError): abort(400, "Invalid report fields")
    with lock:
        rows = report_rows(kind)
        if kind == "Optimain":
            if any(r.get("request_id")==source_id for r in rows): abort(409, "Already confirmed")
            row["request_id"] = source_id
        if kind == "Optimain":
            status = payload.get("status","Received")
            if status not in ("Received","Transfered"): abort(400)
            if decisions(c,source["windows_user"]).get(source["id"]): abort(409)
            row["status"] = status
        row["confirmed_by"] = USER
        row["confirmed_at"] = datetime.now(timezone.utc).isoformat()
        rows.append(row)
        write(p, {"schema_version":1,"rows":rows})
        if kind == "Optimain": set_status(c,source,status,str(row.get("Remark","")))
    return jsonify(ok=True)

def watch_requests():
    seen = None
    while True:
        try:
            c=config()
            if admin(c):
                snap=refresh_total(c)
                if snap["complete"]:
                    current={request_id(r) for r in snap["rows"] if r["status"]=="Pending"}
                    if seen is not None and current-seen:
                        import winsound
                        winsound.MessageBeep(winsound.MB_ICONASTERISK)
                    seen=current
        except Exception:
            app.logger.exception("Request polling failed")
        time.sleep(5)

if __name__=="__main__":
    try:
        import webview

        with make_server("127.0.0.1", 0, app, threaded=True) as server:
            PORT = server.server_port
            threading.Thread(target=server.serve_forever, daemon=True).start()
            try:
                webview.create_window("Checking Pro", f"http://127.0.0.1:{PORT}/", width=1400, height=900)
                threading.Thread(target=watch_requests, daemon=True).start()
                webview.start()
            finally:
                server.shutdown()
    except Exception:
        try:
            (HOME / "startup-error.log").write_text(traceback.format_exc(), encoding="utf-8")
        except OSError:
            pass
        raise
