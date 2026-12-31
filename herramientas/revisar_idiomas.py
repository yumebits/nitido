#!/usr/bin/env python3
"""Revisa que cada texto del programa tenga traducción en idiomas/*.txt / Checks that every text has a translation.
Uso / usage:  python herramientas/revisar_idiomas.py"""
import pathlib, re, sys

root = pathlib.Path(__file__).resolve().parent.parent
LIT = r'"((?:[^"\\]|\\.)*)"'
SAME = {"Windows Feeds", "Device Metadata", "Copilot", "Clipchamp", "Dev Home", "Power Automate", "Start Experiences", "Microsoft Teams", "To Do", "Xbox", "Xbox Game Bar", "Microsoft 365 (portal)"}

def unesc(s): return s.replace('\\"', '"').replace('\\n', '\n').replace('\\\\', '\\')

def used():
    out = {}
    src = {p.name: p.read_text(encoding="utf-8-sig") for p in (root / "src").glob("*.cs")}
    for name, t in src.items():
        for m in re.finditer(r'L\.T\(' + LIT + r'\)', t): out.setdefault(unesc(m[1]), name)
    for m in re.finditer(r'\bA\(g, [ROX], "[^"]*", ' + LIT + r', ' + LIT, src["Catalog.cs"]): out[unesc(m[1])] = out[unesc(m[2])] = "Catalog.cs"
    for m in re.finditer(r'\bB\(' + LIT + r',\s*"[^"]*",\s*"[^"]*",\s*(?:true|false)(?:,\s*' + LIT + r')?', src["Catalog.cs"]):
        out[unesc(m[1])] = "Catalog.cs"
        if m[2]: out[unesc(m[2])] = "Catalog.cs"
    out["uv (entornos Python)"] = "Catalog.cs"
    for m in re.finditer(r'\bC\(' + LIT + r', "[^"]*="?', src["Catalog.cs"]): out[unesc(m[1])] = "Catalog.cs"
    for m in re.finditer(r'\bE\("[^"]*", ' + LIT + r',\s*' + LIT, src["Explica.cs"]): out[unesc(m[1])] = out[unesc(m[2])] = "Explica.cs"
    for m in re.finditer(r'\{ @"[^"]*", "\d", ' + LIT + r' \}', src["Fichas.cs"]): out[unesc(m[1])] = "Fichas.cs"
    apps = re.search(r'A\(@"(.*?)"\);', src["Fichas.cs"], re.S)[1]
    for l in apps.splitlines(): out[l.split("=", 1)[1].strip()] = "Fichas.cs"
    for m in re.finditer(r'new Look \{ Id = "[^"]*", Name = ' + LIT, src["Ui.cs"]): out[unesc(m[1])] = "Ui.cs"
    for m in re.finditer(r'"([^"|]+)\|[\w.]+\|"', src["App.cs"]): out[m[1]] = "App.cs"
    for m in re.finditer(r'\bG\("[^"]*", (?:true|false), ' + LIT + r', ' + LIT, src["Rescate.cs"]): out[unesc(m[1])] = out[unesc(m[2])] = "Rescate.cs"
    for m in re.finditer(r'"\w+>\d>([^">]+)>([^">]+)"', src["Rescate.cs"]): out[m[1]] = out[m[2]] = "Rescate.cs"
    for x in re.findall(LIT, re.search(r'plain = \{(.*?)\}', src["Ui.cs"])[1]): out[x] = "Ui.cs"
    for g in ("Privacidad", "Rendimiento", "Interfaz", "Sistema"): out[g] = "Catalog.cs"
    return out

def parse(p):
    d, k = {}, None
    for l in p.read_text(encoding="utf-8").splitlines():
        if l.startswith("< "): k = l[2:].replace("\\n", "\n")
        elif l.startswith("> ") and k is not None: d[k] = l[2:].replace("\\n", "\n"); k = None
    return d

need, bad = used(), 0
for p in sorted((root / "idiomas").glob("*.txt")):
    d = parse(p); errs = []
    for k, f in need.items():
        if k not in SAME and k not in d: errs.append(f"falta / missing ({f}): {k!r}")
    for k in d:
        if k not in need: errs.append(f"ya no se usa / unused: {k!r}")
        if "Nítido" in d[k]: errs.append(f"fuera del español va sin tilde: Nitido / write Nitido, no accent: {k!r}")
        for x in ("{0}", "{1}"):
            if (x in k) != (x in d[k]): errs.append(f"{x} no coincide / mismatch: {k!r}")
    print(f"{p.name}: {len(d)} textos, {len(errs)} problemas"); bad += len(errs)
    for e in errs[:200]: print("  " + e)
sys.exit(1 if bad else 0)
