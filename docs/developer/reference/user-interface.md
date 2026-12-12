# User interface scripts

The dashboard is plain HTML, CSS and JavaScript in `src/Apodofos.Core/Web/`.

## app.css

## app.js

| Function | What it does |
|---|---|
| `add(parent, c)` |  |
| `h(tag, props)` |  |
| `ico(name)` |  |
| `clear(el)` |  |
| `num(v, d)` |  |
| `nextFrame(fn)` |  |
| `freshState()` |  |
| `rtype()` | ================= host messaging ================= |
| `rtName()` |  |
| `timeLabel()` |  |
| `applyWording()` |  |
| `versionLabel(rel)` |  |
| `updateBadge()` |  |
| `openTypeMenu()` |  |
| `closeTypeMenu(refocus)` |  |
| `initTypeMenu()` |  |
| `setSource(s)` |  |
| `setAppVersion(v)` |  |
| `showVersion()` |  |
| `notify(n)` |  |
| `fmtDate(d)` |  |
| `setRecent(list)` |  |
| `renderRecent()` |  |
| `host(msg)` |  |
| `toast(msg)` |  |
| `legacyCopy(text)` |  |
| `copyText(text, okMsg)` |  |
| `download(name, text, mime)` |  |
| `copyBtn(getText, label, cls)` |  |
| `effectiveDark()` | ================= theme ================= |
| `toggleTheme()` |  |
| `syncFrameTheme()` |  |
| `onFrameLoad()` |  |
| `ensureReportVisible()` |  |
| `showTable(id)` |  |
| `buildJump()` |  |
| `buildReport()` |  |
| `load(payload)` | ================= load ================= |
| `activateTab(name, focus)` |  |
| `initTabs()` |  |
| `ringColor(score)` | ================= summary ================= |
| `buildSummary()` |  |
| `buildReferences(p)` | ---- referenced documentation, at the end of the Summary tab (data and wording: report.js, so print matches) ---- |
| `refItem(r)` |  |
| `gotoReference(n)` | n = 0: the top of the list |
| `confBadge(c, why)` | ================= findings ================= |
| `sevCounts()` |  |
| `hay(f)` |  |
| `safeUrl(u)` |  |
| `buildFindings()` |  |
| `syncFilters()` |  |
| `applyFilters()` |  |
| `setTech(on)` |  |
| `setOpen(card, id, open)` |  |
| `setAllOpen(open)` |  |
| `gotoFinding(id)` |  |
| `showChart(id)` |  |
| `catalogByUrl(u)` |  |
| `docAnchor(title, url, tip)` |  |
| `docLink(title, url, tip)` | A link plus a small "copy link" button: open it in the browser, or copy it to use elsewhere. |
| `showLearn(tableId)` |  |
| `buildDocs()` | ================= documentation tab ================= |
| `row(d)` |  |
| `addRel(id)` |  |
| `bookRank(b)` |  |
| `apply()` |  |
| `section(title, node)` |  |
| `fcard(f, i)` |  |
| `applyTech(on)` |  |
| `sortRows(rows, idx, dir, isNum)` | ================= grids ================= |
| `makePager(sizes, size, noun, onChange)` |  |
| `btn(label, title, go)` |  |
| `makeGrid(cols, rows, opts)` |  |
| `paint()` |  |
| `buildSqlTab()` | ================= SQL tab ================= |
| `toRow(s)` |  |
| `render()` |  |
| `buildScript()` | ================= script tab ================= |
| `addLines(arr)` |  |
| `showPage(page, size)` |  |
| `trackChart(el, spec, opts)` | ================= charts tab ================= |
| `ensureCharts()` |  |
| `setChartsView(v)` |  |
| `chartPositive(c)` |  |
| `chartCard(c)` |  |
| `buildCurated()` |  |
| `parseNum(s)` | ---- All-metrics explorer ---- |
| `analyzeTable(t)` |  |
| `looksTemporal(labels)` |  |
| `buildExplorer()` |  |
| `hdr(t, i)` |  |
| `info(t)` |  |
| `fillTables()` |  |
| `curTable()` |  |
| `onTable()` |  |
| `drawChips()` |  |
| `draw()` |  |
| `initLayout()` | ================= layout: splitter, collapse, drop ================= |
| `setSplit(pct, save)` |  |
| `end(e)` |  |
| `collapse(which)` |  |
| `openAbout()` |  |
| `closeAbout()` |  |
| `openReport()` |  |
| `dragHas(e)` |  |
| `endDrag()` |  |
| `uniqueIds(svg)` | a cloned inline SVG must not repeat the ids of the original (gradients, title) |
| `boot()` |  |

## charts.js

| Function | What it does |
|---|---|
| `injectStyle()` |  |
| `S(tag, attrs, parent)` | ---------- helpers ---------- |
| `H(tag, cls, parent, text)` |  |
| `T(parent, x, y, text, cls, anchor, extra)` |  |
| `trunc(s, n)` |  |
| `fmt(v)` |  |
| `fmtFull(v)` |  |
| `color(i, name)` |  |
| `niceStep(range, count)` |  |
| `linTicks(min, max, count)` |  |
| `makeScale(values, opts)` | returns scale object {f(v)->0..1, ticks[], min, max} |
| `Chart(el, spec, opts)` | ---------- instance ---------- |
| `show(i, evt)` |  |
| `setCenter(a, b)` |  |
| `reset()` |  |

## icon.svg

## index.html

## report.css

## report.js

| Function | What it does |
|---|---|
| `h(tag, props)` |  |
| `add(p, c)` |  |
| `num(v, d)` |  |
| `clip(s, n)` |  |
| `safeUrl(u)` |  |
| `extLink(url, text, cls)` |  |
| `references(A)` |  |
| `typ(A)` |  |
| `timeLabel(A)` |  |
| `product(A)` |  |
| `cleanVersion(v)` | ---- the application version shown on screen and on every printed report: never a made-up number ---- |
| `versionText(app, engine)` | app: what the running application reported (desktop host only); engine: meta.analyzerVersion, which saved pages carry too |
| `sec(title, cls)` |  |
| `ring(A)` |  |
| `circle(cls, stroke, dash)` |  |
| `cover(A, o)` |  |
| `health(A)` |  |
| `quality(A)` |  |
| `kpis(A)` |  |
| `plan(A)` |  |
| `causes(A)` |  |
| `sub(title, node)` |  |
| `refMark(r)` | the "[3]" in front of a citation: a link to that entry of the reference list (it stays a link in the PDF) |
| `finding(A, f, n, refs)` |  |
| `findings(A, refs)` |  |
| `charts(A, o)` |  |
| `topSql(A)` |  |
| `referenceList(A, refs)` | the consolidated reference list; each entry links to the findings that cite it |
| `cite(f)` |  |
| `facts(A)` |  |
| `foot(A, o)` |  |
| `build(analysis, o)` | Builds the report element. analysis: the dashboard payload's analysis object (already normalised by the app). |
