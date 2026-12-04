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


def request_summary(page, extra_requests=0):
    orders = [["Pur. Doc.", "Item", "Material", "PO Quantity", "OUn", "Doc. Date"],
              [PO, "10", SAP, "1,", "PC", "2026-11-16"]]
    receipts = [["Purchase order", "Item", "Material", "Movement Type", "Qty in unit of entry",
                 "Unit of Entry", "Material Document", "Material Doc.Item", "Posting Date"],
                *[[PO, "10", SAP, "101", "0,1", "PC", str(i), "1", "2026-11-16"] for i in range(1, 11)]]
    requests = [["File Name", "SAP No", "Requested date", "Qty need to order", "Status", "PO No.",
                 "Stock", "Reorder Point", "Lot size of reorder", "Unit"],
                ["List_2026_WK47.xlsx", SAP, "2026-11-16", "2,125", "Done", PO, "0,", "3,", "1,25", "PC"]]
    requests.extend(requests[1][:] for _ in range(extra_requests))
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


def request_languages(page):
    request_summary(page, extra_requests=53)
    requests = []
    page.on("request", lambda request: requests.append(request.url))
    html = page.locator("html")
    english = page.locator("#lang-en")
    vietnamese = page.locator("#lang-vi")
    page.locator("#dash-year").select_option(["2026"], force=True)
    page.locator("#dash-search").fill(SAP)
    expect(page.locator("#dash-filter-summary")).to_contain_text("54 / 54")
    page.locator("#dash-next").click()
    expect(page.locator("#dash-page-info")).to_have_text("51–54 / 54 yêu cầu")
    english.click()
    expect(html).to_have_attribute("lang", "en")
    expect(english).to_have_attribute("aria-pressed", "true")
    expect(page.locator("#tab-request-dashboard")).to_have_attribute("aria-selected", "true")
    expect(page.locator("#dash-page-info")).to_have_text("51–54 / 54 requests")
    expect(page.locator("#dash-search")).to_have_value(SAP)
    assert page.locator("#dash-year").evaluate("(el) => el.value") == "2026"
    expect(page.locator("#dash-trend-chart svg")).to_have_attribute("aria-label", "Request value in EUR by period")
    expect(page.locator('#dash-kpis [data-metric="total"]')).to_contain_text("Total requests")

    dashboard = download(page, "#dash-export").active
    assert dashboard["AA1"].value == "EUR valuation method"
    expect(page.locator("#dash-detail-body tr").first).to_contain_text("Fully received")
    page.locator("#dash-detail-body tr").first.dblclick()
    expect(page.locator("#request-dialog-title")).to_contain_text(f"Request {SAP}")
    expect(page.locator("#request-detail-fields")).to_contain_text("Stock at request time")
    expect(page.locator("#request-dialog-close")).to_have_text("Close ×")
    page.locator("#request-dialog-close").click()

    page.locator("#tab-request").click()
    material = download(page, "#request-export").active
    assert (material["E1"].value, material["K1"].value, material["N1"].value) == (
        "Requested quantity", "PO quantity", "Match result")
    assert material["N2"].value == "Fully received" and material["C2"].value == SAP
    quantity(material["E2"], 2.125)
    expect(page.locator("#request-body tr").first).to_contain_text("2.13")

    page.locator("#tab-po-gr").click()
    po = download(page, "#export-btn").active
    assert (po["A1"].value, po["G1"].value, po["M1"].value) == (
        "PO week", "Ordered quantity", "Outstanding quantity")
    assert po["F2"].number_format == "dd/mm/yyyy"
    quantity(po["H2"], 1)
    expect(page.locator("#report-body tr").first).to_contain_text("16/11/2026")
    page.locator("#report-body tr").first.dblclick()
    expect(page.locator("#details-dialog")).to_contain_text("Receipt percentage")
    page.keyboard.press("Escape")
    assert not any(".js?" in url for url in requests), requests

    page.reload()
    expect(html).to_have_attribute("lang", "en")
    expect(page.locator("#report-body")).to_contain_text(PO)
    vietnamese.click()
    expect(page.locator("#tab-po-gr")).to_have_text("▦ Theo dõi PO / GR")
    assert download(page, "#export-btn").active["G1"].value == "SL đặt"

    page.locator("#tab-request").click()
    page.locator("#request-file").set_input_files({
        "name": "Request.js",
        "mimeType": "text/javascript",
        "buffer": b"window.duLieuRequest = [",
    })
    expect(page.locator("#request-source-status")).to_contain_text("thiếu dấu đóng mảng")
    english.click()
    expect(page.locator("#request-source-status")).to_contain_text("has an unclosed array")
    vietnamese.click()
    expect(page.locator("#request-source-status")).to_contain_text("thiếu dấu đóng mảng")


if __name__ == "__main__":
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch()
        for check in (inventory, request_languages):
            page = browser.new_page(locale="vi-VN", accept_downloads=True)
            check(page)
            page.close()
        browser.close()
    print("PASS: Excel quantities, VI/EN headings, report state, persistence and source errors.")
