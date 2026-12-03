(() => {
  "use strict";
  const keys = new Set("checking-active-tab-main checking-language checking-theme checking-rows-per-page checking-report-reminder checking-search-history-v1 checking-material-requests-v1 checking-recent-materials-v2 checking-favorite-materials-v2 checking-workspace-v4 checking-columns-v2 sp_material_unit_conversions_v1".split(" "));
  const token = "__CHECKING_TOKEN__";
  function call(method, body) {
    const xhr = new XMLHttpRequest();
    xhr.open(method, "/__checking_data", false);
    xhr.setRequestHeader("X-Checking-Token", token);
    if (body) xhr.setRequestHeader("Content-Type", "application/json");
    xhr.send(body ? JSON.stringify(body) : null);
    if (xhr.status !== 200) throw new Error("Không thể đọc/ghi OneDrive");
    return JSON.parse(xhr.responseText);
  }
  let state;
  try { state = call("GET"); }
  catch (e) { alert("Không đọc được dữ liệu OneDrive. Ứng dụng sẽ dừng để bảo vệ dữ liệu."); window.stop(); throw e; }
  const get = Storage.prototype.getItem, set = Storage.prototype.setItem, remove = Storage.prototype.removeItem;
  Storage.prototype.getItem = function(key) {
    if (this !== window.localStorage || !keys.has(String(key))) return get.call(this, key);
    return Object.prototype.hasOwnProperty.call(state, key) ? state[key] : null;
  };
  function write(key, value) {
    try { call("POST", {key, value}); }
    catch(e) { alert("Chưa lưu được dữ liệu OneDrive. Hãy kiểm tra kết nối và thử lại."); throw e; }
    if (value === null) delete state[key]; else state[key] = value;
  }
  Storage.prototype.setItem = function(key, value) {
    if (this !== window.localStorage || !keys.has(String(key))) return set.call(this, key, value);
    write(String(key), String(value));
  };
  Storage.prototype.removeItem = function(key) {
    if (this !== window.localStorage || !keys.has(String(key))) return remove.call(this, key);
    write(String(key), null);
  };
})();