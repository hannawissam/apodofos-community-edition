# SPDX-License-Identifier: AGPL-3.0-only
# Copyright (c) 2026 Wissam HANNA
"""Developer documentation of Apodofos Report Analyzer: class reference, UML diagrams and PDF, from the current sources.

    python tools/make-documentation.py                 reference + diagrams + PDF
    python tools/make-documentation.py --reference     reference and diagram sources only (no other tool needed)
    python tools/make-documentation.py --out <folder>  where the PDF and diagram images go

The PDF needs Java, plantuml.jar (the VS Code PlantUML extension, or PLANTUML_JAR) and Microsoft Edge. Everything runs locally.
"""
import argparse
import datetime
import html
import os
import pathlib
import re
import shutil
import subprocess
import tempfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs" / "developer"
REFERENCE = DOCS / "reference"
NAME = "Apodofos Report Analyzer"
TYPES_PER_DIAGRAM = 9

# ---------------------------------------------------------------- reading C#


def blank_literals(text):
    """Returns the source with comments and string contents replaced by spaces (same length), so braces can be counted."""
    pattern = re.compile(
        r'//[^\n]*|/\*.*?\*/|\$*"""+.*?"""+|[$]?@[$]?"(?:""|[^"])*"|\$?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])+\'', re.S)
    return pattern.sub(lambda m: re.sub(r"[^\n]", " ", m.group(0)), text)


def summary_before(text, start):
    """The /// summary immediately above a declaration (attributes in between are skipped)."""
    lines = text[:start].rstrip(" \t").split("\n")[:-1] if text[:start].rstrip(" \t").endswith("\n") else text[:start].split("\n")
    found = []
    for line in reversed(lines):
        s = line.strip()
        if s.startswith("///"):
            found.append(s[3:].strip())
        elif not found and (s.startswith("[") or not s):
            continue
        else:
            break
    doc = " ".join(reversed(found))
    doc = re.sub(r'<(?:see|paramref|typeparamref)\s+(?:cref|name|langword)="(?:[A-Z]:)?([^"]+)"\s*/>', r"\1", doc)
    doc = re.sub(r"<param[^>]*>.*?</param>|<returns>.*?</returns>", "", doc)
    return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", doc))).strip()


TYPE = re.compile(
    r"^[ \t]*(?P<mods>(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|file)\s+)*)"
    r"(?P<kind>record\s+struct|record\s+class|record|class|interface|enum|struct)\s+(?P<name>[A-Z]\w*)", re.M)


def closing_brace(code, opening):
    depth = 0
    for i in range(opening, len(code)):
        if code[i] == "{":
            depth += 1
        elif code[i] == "}":
            depth -= 1
            if depth == 0:
                return i
    return len(code)


def signature_end(code, start, end):
    """Where a declaration's signature stops: the body, "=>", ";" or an initializer, never a default value inside brackets."""
    depth = 0
    for i in range(start, end):
        c = code[i]
        if c in "([":
            depth += 1
        elif c in ")]":
            depth -= 1
        elif depth == 0 and (c in "{;" or (c == "=" and code[i - 1] not in "=!<>" and code[i + 1:i + 2] != "=")):
            return i
    return end


def members_of(text, code, start, end, kind):
    """(signature, summary) of the non-private members declared directly in a type body."""
    body = code[start + 1:end]
    if kind == "enum":
        return [(n, "") for n in re.findall(r"^\s*([A-Z]\w*)", re.sub(r"\[[^\]]*\]", "", body).replace(",", "\n"), re.M)]
    members, depth, at = [], 0, start + 1
    for line in body.split("\n"):
        stripped = line.strip()
        public = stripped.startswith(("public ", "internal ")) or (kind == "interface" and re.match(r"[\w<>\[\]?,. ]+\s+\w+\s*[({<]", stripped))
        if depth == 0 and public and not TYPE.match(line):
            original = text[at:end]
            stop = signature_end(code, at, end)
            signature = re.sub(r"\s+", " ", original[:stop - at] if stop < end else line).strip()
            signature = re.sub(r"^(?:public|internal)\s+", "", signature)
            if signature:
                members.append((signature, summary_before(text, at)))
        depth += line.count("{") - line.count("}")
        at += len(line) + 1
    return members


def read_types(path):
    text = path.read_text(encoding="utf-8-sig").replace("\r\n", "\n")
    code = blank_literals(text)
    types = []
    for m in TYPE.finditer(code):
        i, parens = m.end(), 0
        while i < len(code) and not (parens == 0 and code[i] in "{;"):
            parens += {"(": 1, ")": -1}.get(code[i], 0)
            i += 1
        header = re.sub(r"\s+", " ", code[m.end():i])
        outside = header
        while "(" in outside:
            shorter = re.sub(r"\([^()]*\)", "", outside)
            if shorter == outside:
                break
            outside = shorter
        bases = []
        if " : " in outside or outside.startswith(":"):
            raw = re.sub(r"<[^<>]*>", "", outside.split(":", 1)[1].split(" where ")[0])
            bases = [b.strip().split(".")[-1] for b in raw.split(",") if b.strip()]
        kind = " ".join(m["kind"].split())
        has_body = i < len(code) and code[i] == "{"
        end = closing_brace(code, i) if has_body else i
        members = members_of(text, code, i, end, kind) if has_body else []
        if kind.startswith("record") and header.lstrip().startswith(("(", "<")):
            args = re.search(r"\((.*)\)", text[m.end():i], re.S)
            if args:
                members.insert(0, ("(" + re.sub(r"\s+", " ", re.sub(r"//[^\n]*", "", args.group(1))).strip() + ")", "constructor"))
        types.append({"name": m["name"], "kind": kind, "bases": bases, "summary": summary_before(text, m.start()),
                      "members": members, "file": path.relative_to(ROOT).as_posix(), "body": code[m.start():end + 1]})
    return types


def projects():
    for proj in sorted((ROOT / "src").glob("*/*.csproj")) + sorted((ROOT / "tests").glob("*/*.csproj")):
        files = sorted(p for p in proj.parent.rglob("*.cs") if not {"bin", "obj"} & set(p.parts))
        xml = proj.read_text(encoding="utf-8-sig")
        refs = [pathlib.PureWindowsPath(r).stem for r in re.findall(r'<ProjectReference Include="([^"]+)"', xml)]
        packages = re.findall(r'<PackageReference Include="([^"]+)"', xml)
        yield proj.stem, proj.parent, refs, packages, [t for f in files for t in read_types(f)]


# ---------------------------------------------------------------- writing the reference


def relations(types):
    names = {t["name"] for t in types}
    found = set()
    for t in types:
        for base in t["bases"]:
            if base in names:
                arrow = "..|>" if re.match(r"I[A-Z]", base) and not t["kind"] == "interface" else "--|>"
                found.add((t["name"], arrow, base))
        for other in names - {t["name"]} - set(t["bases"]):
            if re.search(r"\b%s\b" % other, t["body"]):
                found.add((t["name"], "-->", other))
    return sorted(found)


def class_diagram(title, shown, links):
    out = ["@startuml", "title " + title, "hide empty members", "skinparam classAttributeIconSize 0",
           "skinparam shadowing false", "left to right direction"]
    inside = {t["name"] for t in shown}
    for t in shown:
        keyword = {"interface": "interface", "enum": "enum"}.get(t["kind"], "class")
        stereo = " <<record>>" if t["kind"].startswith("record") else ""
        out.append("%s %s%s {" % (keyword, t["name"], stereo))
        for signature, note in t["members"][:12]:
            line = signature if len(signature) <= 70 else signature[:67] + "..."
            out.append("  " + line.replace("{", "(").replace("}", ")"))
        if len(t["members"]) > 12:
            out.append("  ... %d more" % (len(t["members"]) - 12))
        out.append("}")
    out += ["%s %s %s" % link for link in links if link[0] in inside and link[2] in inside]
    return "\n".join(out + ["@enduml", ""])


def diagram_groups(types):
    """Types of one source folder together, split into readable pages."""
    folders = {}
    for t in types:
        folders.setdefault(pathlib.PurePosixPath(t["file"]).parent.name, []).append(t)
    for folder, group in folders.items():
        for n in range(0, len(group), TYPES_PER_DIAGRAM):
            suffix = "" if len(group) <= TYPES_PER_DIAGRAM else " %d" % (n // TYPES_PER_DIAGRAM + 1)
            yield folder + suffix, group[n:n + TYPES_PER_DIAGRAM]


def first_comment(lines, index):
    """The comment directly above a function: // lines or one block comment. Section dividers are not descriptions."""
    found, i = [], index - 1
    if i >= 0 and lines[i].rstrip().endswith("*/"):
        while i >= 0:
            found.append(lines[i])
            if "/*" in lines[i]:
                break
            i -= 1
        if not found or not found[-1].lstrip().startswith("/*"):
            return ""
    else:
        while i >= 0 and lines[i].lstrip().startswith("//"):
            found.append(lines[i])
            i -= 1
    joined = " ".join(re.sub(r"^\s*(/\*+|\*/|\*|//)|\*+/\s*$", "", line).strip() for line in reversed(found))
    return "" if re.search(r"={3,}|-{3,}", joined) else " ".join(joined.split())


# function name(a) {  |  Type.prototype.name = function (a) {  |  render: function (a) {
JS_FUNCTION = re.compile(
    r"\s{0,4}(?:(?:async\s+)?function\s+(?P<name>[\w$]+)|(?P<assigned>(?:[\w$]+\.)+[\w$]+)\s*=\s*function|(?P<key>render): function)"
    r"\s*(?P<args>\([^)]*\))")

WEB_FILES = {
    "app.css": "Styles of the dashboard: theme colours (light and dark), layout, tabs, findings, grids, charts and print rules.",
    "app.js": "The dashboard itself (window.AwrApp): loads the analysis, draws the six tabs and talks to the host.",
    "charts.js": "Dependency-free SVG chart library (window.AwrCharts): bar, column, line, stacked and donut charts.",
    "icon.svg": "The application icon shown in the header; tools/IconGen produces the .ico and .png files.",
    "index.html": "The page skeleton: header, report pane, tabs, About box and the security policy. The export inlines the other files into it.",
    "report.css": "Styles of the print and PDF report.",
    "report.js": "Builds the print and PDF report (window.AwrReport) from the same analysis as the dashboard.",
}


def javascript_reference():
    out = ["# User interface scripts", "", "The dashboard is plain HTML, CSS and JavaScript in `src/Apodofos.Core/Web/`."]
    undescribed = []
    for path in sorted((ROOT / "src" / "Apodofos.Core" / "Web").glob("*")):
        out += ["", "## " + path.name, "", WEB_FILES.get(path.name, "")]
        if path.name not in WEB_FILES:
            undescribed.append(path.name + " (add it to WEB_FILES)")
        if path.suffix != ".js":
            continue
        lines = path.read_text(encoding="utf-8-sig").replace("\r\n", "\n").split("\n")
        out += ["", "| Function | What it does |", "|---|---|"]
        for i, line in enumerate(lines):
            m = JS_FUNCTION.match(line)
            if m:
                name = m["name"] or m["assigned"] or m["key"]
                description = first_comment(lines, i)
                if not description:
                    undescribed.append("%s: %s (line %d)" % (path.name, name, i + 1))
                out.append("| `%s%s` | %s |" % (name, m["args"], description.replace("|", "/")))
    return "\n".join(out) + "\n", undescribed


def write_reference():
    if REFERENCE.exists():
        shutil.rmtree(REFERENCE)
    REFERENCE.mkdir(parents=True)
    all_projects = list(projects())
    edges = ["[%s] --> [%s]" % (name, r) for name, _, refs, _, _ in all_projects for r in refs]
    (REFERENCE / "projects.puml").write_text("\n".join(
        ["@startuml", "title Projects and their references", "skinparam shadowing false"]
        + ["[%s]" % p[0] for p in all_projects] + edges + ["@enduml", ""]), encoding="utf-8", newline="\n")
    missing = []
    for name, folder, refs, packages, types in all_projects:
        out = ["# " + name, "", "Folder `%s`. References: %s. Packages: %s." % (
            folder.relative_to(ROOT).as_posix(), ", ".join(refs) or "none", ", ".join(packages) or "none")]
        for t in sorted(types, key=lambda t: (t["file"], t["name"])):
            out += ["", "## " + t["name"], "",
                    "*%s* in `%s`%s" % (t["kind"], t["file"], " — extends or implements " + ", ".join(t["bases"]) if t["bases"] else "")]
            if t["summary"]:
                out += ["", t["summary"]]
            else:
                missing.append("%s (%s)" % (t["name"], t["file"]))
            if t["members"]:
                out.append("")
                out += ["- `%s`%s" % (s.replace("`", "'"), " — " + d if d else "") for s, d in t["members"]]
        (REFERENCE / (name + ".md")).write_text("\n".join(out) + "\n", encoding="utf-8", newline="\n")
        if types and not name.endswith("Tests"):
            links = relations(types)
            for label, shown in diagram_groups(types):
                slug = "%s-%s" % (name, label.replace(" ", "-"))
                (REFERENCE / (slug + ".puml")).write_text(class_diagram(name + ": " + label, shown, links), encoding="utf-8", newline="\n")
    scripts, undescribed = javascript_reference()
    (REFERENCE / "user-interface.md").write_text(scripts, encoding="utf-8", newline="\n")
    if undescribed:
        raise SystemExit("Without a description (write a comment above the function):\n  " + "\n  ".join(undescribed))
    return all_projects, missing


# ---------------------------------------------------------------- PDF


def inline(text, anchors):
    parts = re.split(r"(`[^`]*`)", text)
    for i, part in enumerate(parts):
        if i % 2:
            parts[i] = "<code>%s</code>" % html.escape(part[1:-1])
            continue
        part = html.escape(part, quote=False)
        part = re.sub(r"\*\*(.+?)\*\*", r"<strong>\1</strong>", part)
        part = re.sub(r"(?<!\w)\*(.+?)\*(?!\w)", r"<em>\1</em>", part)
        parts[i] = re.sub(r"\[([^\]]+)\]\(([^)]+)\)", r"\1", part)
    return "".join(parts)


def markdown(text, images, toc, shift=0):
    """The small subset of Markdown the guide and the reference use."""
    out, lines, i = [], text.split("\n"), 0
    while i < len(lines):
        line = lines[i]
        if line.startswith("```"):
            block = []
            i += 1
            while i < len(lines) and not lines[i].startswith("```"):
                block.append(lines[i])
                i += 1
            out.append("<pre>%s</pre>" % html.escape("\n".join(block)))
        elif m := re.match(r"(#{1,4})\s+(.*)", line):
            level = min(len(m[1]) + shift, 5)
            anchor = "h%d" % len(toc)
            toc.append((level, re.sub(r"[`*]", "", m[2]), anchor))
            out.append('<h%d id="%s">%s</h%d>' % (level, anchor, inline(m[2], None), level))
        elif m := re.match(r"!\[([^\]]*)\]\(([^)]+)\)", line):
            out.append('<figure>%s<figcaption>%s</figcaption></figure>' % (images[m[2]], html.escape(m[1])))
        elif line.startswith("|"):
            rows = []
            while i < len(lines) and lines[i].startswith("|"):
                if not re.match(r"\|[\s:|-]+\|$", lines[i]):
                    rows.append([c.strip() for c in lines[i].strip().strip("|").split("|")])
                i += 1
            out.append("<table>%s</table>" % "".join(
                "<tr>%s</tr>" % "".join("<%s>%s</%s>" % (t, inline(c, None), t) for c in r)
                for n, r in enumerate(rows) for t in ["th" if n == 0 else "td"]))
            continue
        elif m := re.match(r"(\s*)([-*]|\d+\.)\s+(.*)", line):
            tag = "ol" if m[2][0].isdigit() else "ul"
            items = []
            while i < len(lines) and (n := re.match(r"(\s*)([-*]|\d+\.)\s+(.*)", lines[i])):
                items.append(n[3])
                i += 1
                while i < len(lines) and lines[i].startswith("  ") and not re.match(r"\s*([-*]|\d+\.)\s", lines[i]):
                    items[-1] += " " + lines[i].strip()
                    i += 1
            out.append("<%s>%s</%s>" % (tag, "".join("<li>%s</li>" % inline(x, None) for x in items), tag))
            continue
        elif line.strip():
            block = [line.strip()]
            while i + 1 < len(lines) and lines[i + 1].strip() and not re.match(r"(#|\||```|!\[|\s*([-*]|\d+\.)\s)", lines[i + 1]):
                i += 1
                block.append(lines[i].strip())
            out.append("<p>%s</p>" % inline(" ".join(block), None))
        i += 1
    return "\n".join(out)


# Documents the guide and the code comments refer to. Each becomes a chapter, so the PDF can be read on its own.
CHAPTERS = [
    ("Messages and data between the dashboard and the application", "docs/ui-contract.md"),
    ("Releasing on Windows and Linux", "docs/release.md"),
    ("Building for Linux", "docs/linux-build.md"),
    ("Which analysis uses each report section", "docs/coverage-matrix.md"),
    ("Features and release history", "RELEASE-NOTES.md"),
]
# legal files that are shipped with the product and not reproduced here
NAMED_ONLY = {"THIRD-PARTY-NOTICES.md": "the third-party notices", "TRADEMARK.md": "the trademark policy"}


def chapters(images, toc):
    """Each referenced document in full, under its chapter title, with the file it is edited in."""
    out = []
    for number, (title, path) in enumerate(CHAPTERS):
        text = (ROOT / path).read_text(encoding="utf-8-sig").replace("\r\n", "\n")
        text = re.sub(r"(?m)\A(?:\s*<!--(?:.|\n)*?-->)?\s*# .*$", "", text, count=1)
        if len(text.split()) < 50:
            raise SystemExit("Nothing to put in the chapter of " + path)
        text = re.sub(r"(?m)^> ?", "", text)
        out.append(markdown("# " + title, images, toc))
        out.append("<p>{{edited:%d}}</p>" % number)
        out.append(markdown(text, images, toc, shift=1))
    return out


def stand_alone(body):
    """Names the chapter wherever another document is mentioned, and stops while a mention has no chapter."""
    for title, path in CHAPTERS:
        name = path.split("/")[-1]
        body = re.sub(r"(?:<code>)?(?<![\w.-])(?:docs/)?%s(?![\w-])(?:</code>)?" % re.escape(name),
                      "the chapter &quot;%s&quot;" % title, body)
    for name, words in NAMED_ONLY.items():
        body = body.replace("<code>%s</code>" % name, words).replace(name, words)
    body = body.replace(" at the repository root lists every", " lists every")
    body = re.sub(r"(<(?:p|li|td)>)the chapter ", r"\1The chapter ", body)
    outside = sorted(set(re.findall(r"[\w./-]+\.md\b", re.sub(r"<svg.*?</svg>|<[^>]+>", " ", body, flags=re.S))))
    if outside:
        raise SystemExit("The document points to files it does not contain: " + ", ".join(outside))
    for number, (title, path) in enumerate(CHAPTERS):
        body = body.replace("{{edited:%d}}" % number, "<em>Edited in the repository as <code>%s</code>.</em>" % path)
    return body


def find_jar():
    if os.environ.get("PLANTUML_JAR"):
        return pathlib.Path(os.environ["PLANTUML_JAR"])
    found = sorted((pathlib.Path.home() / ".vscode" / "extensions").glob("jebbs.plantuml-*/plantuml.jar"))
    if not found:
        raise SystemExit("plantuml.jar not found: install the VS Code PlantUML extension or set PLANTUML_JAR.")
    return found[-1]


def find_edge():
    for base in (os.environ.get("PROGRAMFILES(X86)"), os.environ.get("PROGRAMFILES")):
        path = pathlib.Path(base or "") / "Microsoft" / "Edge" / "Application" / "msedge.exe"
        if base and path.exists():
            return path
    raise SystemExit("Microsoft Edge not found.")


def render_diagrams(work):
    sources = sorted((DOCS / "diagrams").glob("*.puml")) + sorted(REFERENCE.glob("*.puml"))
    for s in sources:
        shutil.copy(s, work / s.name)
    subprocess.run(["java", "-DPLANTUML_LIMIT_SIZE=16384", "-jar", str(find_jar()), "-charset", "UTF-8", "-tsvg",
                    "-Playout=smetana", str(work / "*.puml")], check=True)
    images = {}
    for s in sources:
        svg = (work / (s.stem + ".svg")).read_text(encoding="utf-8")
        if "Syntax Error" in svg:
            raise SystemExit("Diagram with a syntax error: " + str(s))
        images[s.stem] = svg[svg.index("<svg"):]
    return images


STYLE = """
@page { size: A4; margin: 16mm 14mm 18mm; @bottom-right { content: counter(page); font: 8pt Segoe UI, sans-serif; color: #666 } }
body { font: 9.5pt/1.45 'Segoe UI', sans-serif; color: #1c2430 }
h1 { font-size: 19pt; color: #0f4c5c; page-break-before: always; border-bottom: 2px solid #0f4c5c; padding-bottom: 4px }
h2 { font-size: 13.5pt; color: #0f4c5c; margin-top: 18px; page-break-after: avoid }
h3 { font-size: 11pt; margin-bottom: 4px; page-break-after: avoid } h4, h5 { page-break-after: avoid }
code, pre { font: 8.3pt Consolas, monospace; overflow-wrap: anywhere }
pre { background: #f3f5f7; border-left: 3px solid #0f4c5c; padding: 8px 10px; white-space: pre-wrap }
table { border-collapse: collapse; width: 100%; margin: 8px 0 } th, td { border: 1px solid #c9d1d9; padding: 3px 6px; text-align: left; vertical-align: top }
th { background: #e8eef1 } tr { page-break-inside: avoid }
figure { margin: 10px 0; text-align: center; page-break-inside: avoid } figure svg { max-width: 100%; max-height: 230mm; height: auto !important; width: auto !important }
figcaption { font-size: 8pt; color: #555 }
.cover { height: 240mm; display: flex; flex-direction: column; justify-content: center } .cover div { font-size: 30pt; color: #0f4c5c; font-weight: 600 }
.toc a { display: block; text-decoration: none; color: #1c2430 } .toc .l1 { font-weight: 600; margin-top: 7px } .toc .l2 { margin-left: 16px }
"""


def version():
    return re.search(r"<Version>([^<]+)</Version>", (ROOT / "Directory.Build.props").read_text(encoding="utf-8")).group(1)


def commit():
    r = subprocess.run(["git", "-C", str(ROOT), "rev-parse", "--short", "HEAD"], capture_output=True, text=True)
    return r.stdout.strip() or "unknown"


def make_pdf(all_projects, out):
    out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        work = pathlib.Path(tmp)
        images = render_diagrams(work)
        toc = []
        body = [markdown((DOCS / "guide.md").read_text(encoding="utf-8"), images, toc)]
        body.append(markdown("# Class diagrams", images, toc))
        for stem in sorted((p.stem for p in REFERENCE.glob("*.puml")), key=lambda s: (s != "projects", s)):
            body.append("<figure>%s</figure>" % images[stem])
        body.append(markdown("# Class reference", images, toc))
        order = [p[0] for p in all_projects]
        order.sort(key=lambda n: n.endswith("Tests"))
        for name in order + ["user-interface"]:
            body.append(markdown((REFERENCE / (name + ".md")).read_text(encoding="utf-8"), images, toc, shift=1))
        body += chapters(images, toc)
        stamp = "Version %s, commit %s, %s" % (version(), commit(), datetime.date.today().isoformat())
        cover = '<div class="cover"><div>%s</div><h2>Developer documentation</h2><p>%s</p></div>' % (NAME, stamp)
        contents = '<h1>Contents</h1><div class="toc">%s</div>' % "".join(
            '<a class="l%d" href="#%s">%s</a>' % (lv, a, html.escape(t)) for lv, t, a in toc if lv <= 2)
        page = work / "doc.html"
        page.write_text('<!doctype html><meta charset="utf-8"><title>%s</title><style>%s</style>%s%s%s'
                        % (NAME, STYLE, cover, contents, stand_alone("\n".join(body))), encoding="utf-8")
        pdf = out / ("%s - Developer documentation %s.pdf" % (NAME, version()))
        subprocess.run([str(find_edge()), "--headless", "--disable-gpu", "--no-pdf-header-footer", "--disable-background-networking",
                        "--user-data-dir=" + str(work / "edge"), "--print-to-pdf=" + str(pdf), page.as_uri()],
                       check=True, timeout=300)
        pictures = out / "Diagrams"
        if pictures.exists():
            shutil.rmtree(pictures)
        pictures.mkdir()
        for svg in work.glob("*.svg"):
            shutil.copy(svg, pictures / svg.name)
    return pdf


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference", action="store_true", help="only regenerate docs/developer/reference")
    parser.add_argument("--out", type=pathlib.Path, default=ROOT.parent / "Documentation" / NAME)
    args = parser.parse_args()
    all_projects, missing = write_reference()
    count = sum(len(p[4]) for p in all_projects)
    print("Reference: %d projects, %d types, %d without a /// summary." % (len(all_projects), count, len(missing)))
    for m in missing:
        if "tests/" not in m:
            print("  no summary: " + m)
    if not args.reference:
        print("PDF: %s" % make_pdf(all_projects, args.out))


if __name__ == "__main__":
    main()
