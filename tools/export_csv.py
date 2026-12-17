"""Writes the 12 seed CSV files from Aluminium_data_foundation.xlsx.

Usage:  python export_csv.py Aluminium_data_foundation.xlsx Velux/Velux.Api/Data/csv
Requires: pip install openpyxl

Reads only the "Database table: X" blocks (red header columns). Green background
columns and helper columns are skipped. Writes calculated values, not formulas.
"""
import csv, datetime, decimal, os, sys
import openpyxl

RED = "FFC8102E"  # fill colour of the red database columns

# Column order in the existing CSV files (the seed reads by column name, this keeps diffs clean).
ORDER = {
    "MaterialCategory": ["Id", "Name", "FunctionalUnit", "KgPerFunctionalUnit"],
    "TechnicalRequirement": ["Id", "Property", "RequiredValue", "Unit", "MaterialCategoryId"],
    "TechnicalSpecification": ["Id", "Property", "Value", "Unit", "MaterialAlternativeId"],
}
SKIP_IDS = {"SUP-NOVELIS"}  # created during TC2, not seeded


def fmt(v):
    if v is None or v == "":
        return ""
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, datetime.datetime):
        return v.date().isoformat()
    if isinstance(v, datetime.date):
        return v.isoformat()
    if isinstance(v, (int, float)):
        d = decimal.Decimal(repr(v)).quantize(decimal.Decimal("0.01"), rounding=decimal.ROUND_HALF_UP)
        return format(d.normalize(), "f")
    s = str(v).strip()
    return {"Not met": "NotMet"}.get(s, s)


def main(xlsx, out_dir):
    wb = openpyxl.load_workbook(xlsx, data_only=True)        # values
    wf = openpyxl.load_workbook(xlsx)                         # fills
    tables = {}
    for ws in wb.worksheets:
        fs = wf[ws.title]
        for row in ws.iter_rows():
            for c in row:
                if isinstance(c.value, str) and c.value.startswith("Database table:"):
                    name = c.value.split(":", 1)[1].strip()
                    hr = c.row + 1
                    cols = [cc for cc in range(1, ws.max_column + 1)
                            if fs.cell(hr, cc).fill.fill_type and fs.cell(hr, cc).fill.fgColor.rgb == RED
                            and ws.cell(hr, cc).value]
                    header = [str(ws.cell(hr, cc).value).strip() for cc in cols]
                    rows, r = [], hr + 1
                    while ws.cell(r, cols[0]).value not in (None, ""):
                        rows.append([ws.cell(r, cc).value for cc in cols]); r += 1
                    tables[name] = (header, rows)
    if len(tables) != 12:
        sys.exit(f"Expected 12 tables, found {len(tables)}: {sorted(tables)}")
    os.makedirs(out_dir, exist_ok=True)
    for name, (header, rows) in tables.items():
        order = ORDER.get(name, header)
        idx = [header.index(h) for h in order]
        with open(os.path.join(out_dir, name + ".csv"), "w", newline="", encoding="utf-8") as f:
            w = csv.writer(f, delimiter=",", quoting=csv.QUOTE_MINIMAL, lineterminator="\n")
            w.writerow(order)
            for row in rows:
                if row[0] in SKIP_IDS:
                    continue
                w.writerow([fmt(row[i]) for i in idx])
        print(f"{name}.csv: {sum(1 for r in rows if r[0] not in SKIP_IDS)} rows")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
