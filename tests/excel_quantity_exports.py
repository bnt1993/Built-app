"""Run with Python Playwright (Chromium) and openpyxl installed."""
import json
from pathlib import Path

from openpyxl import load_workbook
from playwright.sync_api import expect, sync_playwright


ROOT = Path(__file__).resolve().parents[1]
SAP = "001234"
PO = "4800001020"


def script(name, rows):
    return f"window.{name} = {json.dumps(rows)};"


def open_app(page, filename, sources):
    def serve(route):
        name = route.request.url.split("?", 1)[0].rsplit("/", 1)[-1]
        if name == filename:
            route.fulfill(path=ROOT / filename, content_type="text/html")
        elif name in sources:
            route.fulfill(body=sources[name], content_type="application/javascript")
        else:
            route.fulfill(status=404, body="")

    page.route("http://warehouse.test/**", serve)
    page.goto(f"http://warehouse.test/{filename}")


def download(page, selector):
    with page.expect_download() as event:
        page.locator(selector).click()
    with event.value.path().open("rb") as stream:
        return load_workbook(stream)


def quantity(cell, value):
    assert (cell.data_type, cell.value) == ("n", value), (cell.coordinate, cell.value)
    if cell.number_format != "General":
        if int(value) == value:
            assert cell.number_format == "#,##0", (cell.coordinate, cell.number_format)
        else:
            assert cell.number_format.startswith("#,##0.0"), (cell.coordinate, cell.number_format)


def inventory(page):
    stock = [["Material", "Description", "Part No", "Stock", "Reorder Point", "Min. Lot Sze", "Price"],
             [SAP, "Valve", "0005", "1250,", "1,25", "2,", 5]]
    history = [["Posting Date", "Movement Type", "Material", "Qty in unit of entry", "Unit of Entry"],
               ["16/11/2026", "OUTPUT", SAP, "-0,125", "PC"]]
    catalog = 'const DATABASE_HEADERS=["Material","Material Description","Reorder Point","Min. Lot Sze"];' + \
              'const DATABASE_DATA=[["001234","Valve","1,25","2,"]];'
    open_app(page, "Checking.html", {
        "data.js": script("duLieuCongTy", stock),
        "History.js": script("materialHistory", history),
        "Database.js": catalog,
        "manifest.js": script("MaterialImageManifest", {"version": 2, "complete": True, "materials": {}}),
    })
    row = page.locator("#than-bang tr[data-row-index]").first
    expect(row).to_contain_text(SAP)
    report = download(page, "#btn-xuat-excel")
    detail = report.worksheets[1]
    assert detail["A7"].value == SAP and detail["C7"].value == "0005"
    quantity(detail["D7"], 1250)
    quantity(detail["E7"], 1.25)
    quantity(detail["F7"], 2)
    assert detail["H7"].data_type == "f"

    row.dblclick()
    expect(page.locator("#material-history-body")).to_contain_text("0,125")
    history_sheet = download(page, "#material-history-export").active
    qty_col = next(c.column for c in history_sheet[6] if "Số lượng" in str(c.value))
    quantity(history_sheet.cell(7, qty_col), -0.125)
    page.locator('#material-history-dialog button[data-i18n="materialHistoryClose"]').click()

    row.click(button="right")
    page.locator('[data-stock-menu-action="request"]').click()
    page.locator("#request-qty").fill("2.125")
    page.locator('#request-dialog button[data-i18n="requestSubmit"]').click()
    expect(page.locator("#request-dialog")).to_be_hidden()
    page.locator("#tab-requests").click()
    requests = download(page, "#request-export").active
    assert requests["B2"].value == SAP
    quantity(requests["D2"], 1250)
    quantity(requests["G2"], 2.125)

    page.locator("#tab-catalog").click()
    expect(page.locator("#catalog-rows")).to_contain_text(SAP)
    master = download(page, "#catalog-export").active
    quantity(master["G2"], 1.25)
    quantity(master["H2"], 2)


def request_summary(page):
    orders = [["Pur. Doc.", "Item", "Material", "PO Quantity", "OUn", "Doc. Date"],
              [PO, "10", SAP, "1,", "PC", "2026-11-16"]]
    receipts = [["Purchase order", "Item", "Material", "Movement Type", "Qty in unit of entry",
                 "Unit of Entry", "Material Document", "Material Doc.Item", "Posting Date"],
                *[[PO, "10", SAP, "101", "0,1", "PC", str(i), "1", "2026-11-16"] for i in range(1, 11)]]
    requests = [["File Name", "SAP No", "Requested date", "Qty need to order", "Status", "PO No.",
                 "Stock", "Reorder Point", "Lot size of reorder", "Unit"],
                ["List_2026_WK47.xlsx", SAP, "2026-11-16", "2,125", "Done", PO, "0,", "3,", "1,25", "PC"]]
    open_app(page, "Request.html", {"PO.js": script("duLieuPO", orders), "GR.js": script("duLieuGR", receipts),
                                    "Request.js": script("duLieuRequest", requests)})
    expect(page.locator("#report-body")).to_contain_text(PO)
    report = download(page, "#export-btn").active
    quantity(report["G2"], 1)
    quantity(report["H2"], 1)
    quantity(report["M2"], 0)
    # Reversing decimal receipts should leave a true zero. A tiny valid receipt
    # must also survive, even when JavaScript prints it in scientific notation.
    cases = page.evaluate("""([orders, header, po, sap]) => {
      const check = entries => {
        const movements = entries.map(([movement, qty], i) =>
          [po, "10", sap, movement, qty, "PC", String(i + 1), "1", "2026-11-16"]);
        return POGR.buildReport(orders, [header, ...movements]).rows[0].grQty;
      };
      return [check([["101", "0,1"], ["101", "0,2"], ["102", "0,3"]]),
              check([["101", "0,0000001"]])];
    }""", [orders, receipts[0], PO, SAP])
    assert cases == [0, 0.0000001]
    for tab, export in [("#tab-request", "#request-export"), ("#tab-request-dashboard", "#dash-export")]:
        page.locator(tab).click()
        expect(page.locator(export)).to_be_enabled()
        sheet = download(page, export).active
        assert sheet["I2"].value == PO
        for ref, value in [("E2", 2.125), ("K2", 1), ("L2", 1), ("R2", 0), ("S2", 3), ("T2", 1.25)]:
            quantity(sheet[ref], value)


if __name__ == "__main__":
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for check in (inventory, request_summary):
            page = browser.new_page(locale="vi-VN", accept_downloads=True)
            check(page)
            page.close()
        browser.close()
    print("PASS: quantity values, cell types and number formats across seven Excel downloads.")
