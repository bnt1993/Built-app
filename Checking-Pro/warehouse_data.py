import json, os, tempfile
from pathlib import Path
from openpyxl import load_workbook

def read_json(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))

def atomic_json(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    fd, tmp = tempfile.mkstemp(dir=path.parent)
    try:
        with os.fdopen(fd, "w", encoding="utf-8") as f:
            json.dump(value, f, ensure_ascii=False, indent=2)
            f.flush()
            os.fsync(f.fileno())
        os.replace(tmp, path)
    finally:
        if os.path.exists(tmp):
            os.unlink(tmp)

def employee(path, windows_user):
    matches = [r for r in read_json(path)["employees"] if r["windows_user"].casefold() == windows_user.casefold()]
    if len(matches) != 1 or not matches[0].get("active", False):
        raise PermissionError("Tài khoản chưa được cấp quyền")
    return matches[0]

def excel_rows(path, sheet=None):
    book = load_workbook(path, read_only=True, data_only=True)
    try:
        rows = iter(book[sheet or book.sheetnames[0]].values)
        headers = [str(v or "").strip() for v in next(rows)]
        if len(set(headers)) != len(headers) or not all(headers):
            raise ValueError("Tiêu đề cột trống hoặc trùng")
        return [dict(zip(headers, r)) for r in rows if any(v is not None for v in r)]
    finally:
        book.close()

def import_employees(path, permission_path, actor, sheet=None):
    if employee(permission_path, actor)["role"] != "admin":
        raise PermissionError("Admin only")
    old = read_json(permission_path)
    existing = {r["windows_user"].casefold(): r for r in old["employees"]}
    result = []
    ids, users = set(), set()
    for row in excel_rows(path, sheet):
        r = {k: str(row[h] or "").strip() for k,h in {
            "name":"Tên nhân viên", "employee_id":"Mã NV", "area":"Khu vực",
            "workshop":"Xưởng", "windows_user":"User Windows"}.items()}
        u = r["windows_user"].casefold()
        eid = r["employee_id"].casefold()
        if not all(r.values()) or u in users or eid in ids:
            raise ValueError("Thiếu dữ liệu hoặc trùng mã NV/User")
        users.add(u); ids.add(eid)
        prior = existing.get(u, {})
        r.update(role=prior.get("role","employee"), view_price=prior.get("view_price",False), active=prior.get("active",True))
        result.append(r)
    if not any(r["windows_user"].casefold()==actor.casefold() and r["role"]=="admin" and r["active"] for r in result):
        raise ValueError("Không được loại bỏ Admin hiện tại")
    atomic_json(permission_path, {"version":1,"employees":result})

def local_requests():
    return Path(os.environ["LOCALAPPDATA"]) / "WarehouseManagement" / "requests.json"

def save_requests(rows, network_path=None):
    atomic_json(local_requests(), rows)
    if network_path:
        try:
            atomic_json(network_path, rows)
        except OSError:
            return False
    return True
