# User interface scripts

The dashboard is plain HTML, CSS and JavaScript in `src/Apodofos.Core/Web/`.

## app.css

Styles of the dashboard: theme colours (light and dark), layout, tabs, findings, grids, charts and print rules.

## app.js

The dashboard itself (window.AwrApp): loads the analysis, draws the six tabs and talks to the host.

| Function | What it does |
|---|---|
| `add(parent, c)` | Appends a child (node, text or nested array) to an element; null and false are ignored. |
| `h(tag, props)` | Creates an element from a tag, a property map and children. Report text only ever goes through textContent or setAttribute, never innerHTML. |
| `ico(name)` | Builds one of the inline SVG icons listed in ICONS. |
| `$(id)` | Short form of document.getElementById. |
| `clear(el)` | Removes every child of an element and returns it. |
| `num(v, d)` | Formats a number for the screen with at most d decimals (2 by default); "-" when there is no number. |
| `nextFrame(fn)` | Runs a function after the browser has laid the page out (two animation frames), so sizes can be measured. |
| `freshState()` | The UI state of one loaded report: open tab, filters, expanded findings and what has already been built. |
| `rtype()` | The report type of the loaded analysis: AWR, ASH or Statspack. |
| `rtName()` | The report type name used in labels. |
| `timeLabel()` | The wording for "time" in this report type, used in impact percentages. |
| `applyWording()` | Puts the report type into the accessible names of the report pane. |
| `versionLabel(rel)` | Turns a release number into the marketing form (19c, 23ai). |
| `updateBadge()` | Refreshes the report type badge and the check marks of the "Not right?" menu. |
| `openTypeMenu()` | Opens the "Not right?" report type menu and focuses the current choice. |
| `closeTypeMenu(refocus)` | Closes the report type menu, optionally returning focus to its button. |
| `initTypeMenu()` | Wires the report type menu: choosing another type asks the host to re-analyze ({type:'reanalyze'}); arrow keys and Escape work. |
| `setSource(s)` | Host call (window.AwrApp): remembers the source file and how its type was chosen, and updates the title and badge. |
| `setAppVersion(v)` | Host call (window.AwrApp): stores the version of the running application for the About box and the printed report. |
| `showVersion()` | Shows the version in the About box. |
| `notify(n)` | Host call (window.AwrApp): shows or hides the error or warning banner. |
| `fmtDate(d)` | Formats an ISO date (2026-01-31) as 31 Jan 2026. |
| `setRecent(list)` | Host call (window.AwrApp): receives the recent reports and redraws the list (five entries at most). |
| `renderRecent()` | Draws the recent reports of the start screen (desktop host only), with open and remove buttons. |
| `AwrHost.send(msg)` | Sends one message to the host (docs/ui-contract.md) through the shell's own post function or WebView2; returns false when there is no host. |
| `host(msg)` | Sends a message to the desktop host; does nothing in a saved (exported) page. |
| `toast(msg)` | Shows a short message at the bottom of the window for a few seconds. |
| `legacyCopy(text)` | Copies text with a hidden textarea, for browsers without the clipboard API. |
| `copyText(text, okMsg)` | Copies text to the clipboard: host first, then the browser API, then the old method, and tells the user the result. |
| `download(name, text, mime)` | Saves text as a file through the browser (used by the exported page, which has no host). |
| `copyBtn(getText, label, cls)` | A "Copy" button that copies what getText returns and shows "Copied" for a moment. |
| `effectiveDark()` | True when the page is currently drawn with the dark theme. |
| `toggleTheme()` | Switches between light and dark and remembers the choice. |
| `syncFrameTheme()` | Makes the embedded report follow the theme, unless the user set the invert button. |
| `onFrameLoad()` | Runs when the report frame has loaded: adds the highlight style and performs a pending "show in report" jump. |
| `ensureReportVisible()` | Opens the report pane again if it was collapsed. |
| `showTable(id)` | Scrolls the original report to a table and highlights it; remembers the request while the frame is still loading. |
| `buildJump()` | Fills the "Jump to section or table" list from the analysis. |
| `sel.onchange()` | Choosing an entry of the jump list shows that table. |
| `buildReport()` | Builds the print and PDF report (report.js) into the hidden print area, once per loaded report. |
| `load(payload)` | Entry point (window.AwrApp.load): takes {analysis, reportHtml, mode}, normalizes missing fields and draws every tab. |
| `activateTab(name, focus)` | Shows one tab; the charts are built the first time their tab is opened. |
| `initTabs()` | Wires clicks and arrow, Home and End keys on the tab list. |
| `ringColor(score)` | The colour of the health ring for a score. |
| `buildSummary()` | Draws the Summary tab: health ring, warnings, key numbers, "Fix first" plan, top findings and report facts. |
| `buildReferences(p)` | Adds the list of referenced Oracle documentation at the end of the Summary tab. |
| `refItem(r)` | One entry of the reference list, with the findings that cite it. |
| `gotoReference(n)` | Opens the Summary tab at reference n (0: the top of the list) and flashes it. |
| `confBadge(c, why)` | The "Confidence" label of a finding or an action. |
| `sevCounts()` | Counts the findings per severity. |
| `hay(f)` | The lower-case searchable text of a finding, built once. |
| `safeUrl(u)` | Returns the address only when it is https; anything else is never a link. |
| `buildFindings()` | Draws the Findings tab: search, severity and root cause filters, and one card per finding. |
| `syncFilters()` | Makes the filter controls match the state, then applies the filters. |
| `applyFilters()` | Shows or hides the finding cards according to severity, root cause and search. |
| `setTech(on)` | Switches every card between plain English and technical detail. |
| `setOpen(card, id, open)` | Opens or closes one finding card and remembers it. |
| `setAllOpen(open)` | Opens or closes all finding cards. |
| `gotoFinding(id)` | Jumps to a finding (clearing filters that would hide it), opens it and flashes it. |
| `showChart(id)` | Jumps to a curated chart and flashes it. |
| `catalogByUrl(u)` | Finds the offline documentation catalog entry for an address. |
| `docAnchor(title, url, tip)` | Doc links: the export opens them in a new tab; the desktop host opens them in the default browser ({type:'openUrl'}, https only, validated again by the host). Without a host (or with an old one) the link is copied instead. file:/// is never a link. |
| `docLink(title, url, tip)` | A link plus a small "copy link" button: open it in the browser, or copy it to use elsewhere. |
| `showLearn(tableId)` | Shows the "Learn more" links for the report table that is being looked at. |
| `buildDocs()` | Draws the Documentation tab: search, book and tag filters over the offline catalog. |
| `row(d)` | One documentation entry of the Documentation tab. |
| `addRel(id)` | Records a catalog entry as relevant to this report, keeping the order of first mention. |
| `bookRank(b)` | Sort rank of a documentation book: the most useful books first. |
| `apply()` | Applies the documentation search and filters and redraws the list. |
| `section(title, node)` | A titled block inside a finding card. |
| `fcard(f, i)` | Builds one finding card: severity, evidence, recommendations, SQL, documentation and links into the report and charts. |
| `applyTech(on)` | Shows or hides the technical details of this card. |
| `sortRows(rows, idx, dir, isNum)` | Returns the rows sorted by one column, numerically or as text. |
| `makePager(sizes, size, noun, onChange)` | Pager: first / previous / next / last plus a "per page" choice. onChange(page, size) is called after a user action. set(total, page, size) refreshes the status text and the disabled state and returns {start, end, pages, page}. |
| `btn(label, title, go)` | One button of the pager. |
| `makeGrid(cols, rows, opts)` | cols: [{label, num, fmt(v,row), idx}]; rows: arrays. opts: {limit, pageSize, onPageSize(n), onRow(tr,row), cls}. With pageSize the grid shows that many rows at a time with a pager underneath (first/previous/next/last and a rows-per-page choice). |
| `paint()` | Redraws the grid rows for the current sort order and page. |
| `buildSqlTab()` | Draws the SQL tab: filterable, sortable grid of the top statements; a row opens the full text. |
| `toRow(s)` | Turns one statement of the analysis into a grid row. |
| `render()` | Filters and redraws the SQL grid. |
| `buildScript()` | Draws the SQL script tab: every finding's statements as one script to copy or save. Nothing is ever executed. |
| `addLines(arr)` | Appends script lines to the screen, colouring comments and headings. |
| `showPage(page, size)` | Shows one page of findings of the script. |
| `trackChart(el, spec, opts)` | Draws a chart and remembers it, destroying charts whose element has left the page. |
| `ensureCharts()` | Builds the Charts tab on first use (key charts and all-metrics explorer). |
| `setChartsView(v)` | Switches between the key charts and the explorer and redraws charts whose width changed. |
| `chartPositive(c)` | True when every value is positive, so a logarithmic scale makes sense. |
| `chartCard(c)` | Builds one chart card with its explanation, source table link, log scale and data table. |
| `card._mount()` | Draws the chart of this card, called when the card scrolls into view. |
| `buildCurated()` | Builds the key charts grouped by subject; each is drawn when it scrolls into view. |
| `parseNum(s)` | Reads a report cell as a number (thousands separators and % allowed); null when it is not one. |
| `analyzeTable(t)` | Guesses which columns of a table are numbers and which column labels the rows. |
| `looksTemporal(labels)` | True when the labels look like dates or times, so a line chart in report order fits. |
| `buildExplorer()` | Builds the all-metrics explorer that charts any table of the report. |
| `hdr(t, i)` | The heading of a table column, with a fallback name for empty ones. |
| `info(t)` | The cached column analysis of a table. |
| `fillTables()` | Fills the table list, filtered by the search box. |
| `curTable()` | The table selected in the explorer. |
| `onTable()` | Picks sensible defaults for the chosen table and draws it. |
| `drawChips()` | Draws the check boxes of the numeric columns to plot (four at most). |
| `draw()` | Draws the chart and the data grid for the current explorer settings. |
| `initLayout()` | Wires the splitter, pane collapse, theme, About, open, save, print, PDF, keyboard shortcuts and drag and drop. |
| `setSplit(pct, save)` | Sets the width of the report pane (15 to 85 percent) and optionally remembers it. |
| `end(e)` | Ends a splitter drag and saves the position. |
| `collapse(which)` | Collapses or restores the report pane or the analysis pane. |
| `openAbout()` | Opens the About box. |
| `closeAbout()` | Closes the About box. |
| `openReport()` | Asks the desktop host to show the open-file dialog. |
| `dragHas(e)` | True when the drag carries files. |
| `endDrag()` | Hides the drop overlay. |
| `uniqueIds(svg)` | a cloned inline SVG must not repeat the ids of the original (gradients, title) |
| `boot()` | Starts the page: logo, tabs, layout, then loads window.__AWR__. |

## charts.js

Dependency-free SVG chart library (window.AwrCharts): bar, column, line, stacked and donut charts.

| Function | What it does |
|---|---|
| `injectStyle()` | Adds the chart style sheet to the page once. |
| `S(tag, attrs, parent)` | Creates an SVG element with attributes. |
| `H(tag, cls, parent, text)` | Creates an HTML element with a class and text. |
| `T(parent, x, y, text, cls, anchor, extra)` | Creates an SVG text element. |
| `trunc(s, n)` | Shortens a label and adds an ellipsis. |
| `fmt(v)` | Short number for axis and bar labels (K, M, B, T). |
| `fmtFull(v)` | Full number for tooltips and screen readers. |
| `color(i, name)` | The palette colour of series i; "idle", "other" and "free" are grey. |
| `niceStep(range, count)` | A readable step between axis ticks (1, 2, 2.5, 5 or 10 times a power of ten). |
| `linTicks(min, max, count)` | The ticks of a linear axis, rounded outwards. |
| `makeScale(values, opts)` | Returns the axis scale {f(value) from 0 to 1, ticks, min, max}, linear or logarithmic. |
| `Chart(el, spec, opts)` | One chart drawn in an element; it redraws itself when the element changes width. |
| `Chart.prototype.setSpec(spec)` | Stores the chart specification, filling in empty labels and series. |
| `Chart.prototype.update(spec, animate)` | Replaces the specification and redraws. |
| `Chart.prototype.destroy()` | Stops watching the element and empties it. |
| `Chart.prototype.visibleSeries()` | The series that are not switched off in the legend. |
| `Chart.prototype.draw()` | Clears the element and draws the chart for its type; nothing is drawn while it is hidden. |
| `Chart.prototype.showTip(evt, title, rows, anchorEl)` | Shows the tooltip next to the pointer or the focused element, inside the chart. |
| `Chart.prototype.hideTip()` | Hides the tooltip. |
| `Chart.prototype.bindRow(g, title, rows)` | Gives a bar row its tooltip, keyboard focus and spoken description. |
| `Chart.prototype.legend(root, names)` | Draws the legend; clicking an entry hides or shows that series. |
| `Chart.prototype.caption(root, text)` | Adds a caption under the chart. |
| `Chart.prototype.refLine(svg, scale, spec, horiz, x0, x1, y0, y1)` | Draws the dashed reference (threshold) line and its label. |
| `Chart.prototype.hbar(root, W)` | Horizontal bar chart (type "hbar"), the default. |
| `Chart.prototype.bar(root, W)` | Column chart (type "bar"). |
| `Chart.prototype.line(root, W)` | Line chart over time (type "line"), with a hover guide and arrow key reading. |
| `show(i, evt)` | Shows the values of point i on the line chart. |
| `Chart.prototype.stacked(root, W)` | Stacked horizontal bar chart (type "stacked"). |
| `Chart.prototype.donut(root, W)` | Donut chart (type "donut") with its list of slices. |
| `setCenter(a, b)` | Writes the two lines in the middle of the donut. |
| `reset()` | Restores the donut when no slice is highlighted. |
| `render(el, spec, opts)` | Public entry (window.AwrCharts.render): draws a chart into an element, replacing an earlier one. |

## icon.svg

The application icon shown in the header; tools/IconGen produces the .ico and .png files.

## index.html

The page skeleton: header, report pane, tabs, About box and the security policy. The export inlines the other files into it.

## report.css

Styles of the print and PDF report.

## report.js

Builds the print and PDF report (window.AwrReport) from the same analysis as the dashboard.

| Function | What it does |
|---|---|
| `h(tag, props)` | Creates an element with attributes and children; report text is only ever text. |
| `add(p, c)` | Appends a child (node, text or nested array) to an element; null and false are ignored. |
| `num(v, d)` | Formats a number with at most d decimals; "-" when there is no number. |
| `clip(s, n)` | Shortens long text and adds an ellipsis. |
| `safeUrl(u)` | Returns the address only when it is https. |
| `extLink(url, text, cls)` | A link that opens in a new tab without passing the referrer. |
| `references(A)` | One entry per URL, in order of first citation (the findings arrive most severe first). Title, book and section come from the catalogue entry (analysis.docs[]) with the same URL when there is one. Only https addresses get an href. |
| `typ(A)` | The report type: AWR, ASH or Statspack. |
| `timeLabel(A)` | The wording for "time" in this report type. |
| `product(A)` | The product name carried by the analysis. |
| `cleanVersion(v)` | Keeps only a well formed version number (build metadata removed), otherwise empty. |
| `versionText(app, engine)` | The version text: the running application's version, plus the analysis engine's when they differ. |
| `sec(title, cls)` | A titled section of the printed report. |
| `ring(A)` | The health score ring of the printed report. |
| `circle(cls, stroke, dash)` | Adds one circle (track or score arc) to the ring. |
| `cover(A, o)` | Cover block: product, database name, report window and generation date. |
| `health(A)` | Section "Overall health": score, severity counts and the plain-English summary. |
| `quality(A)` | Warnings about the report and the data quality note. |
| `kpis(A)` | Section "Key numbers". |
| `plan(A)` | Section "Fix first": the ranked action plan. |
| `causes(A)` | Section "Root causes" with their related findings. |
| `sub(title, node)` | A titled block inside a finding. |
| `refMark(r)` | the "[3]" in front of a citation: a link to that entry of the reference list (it stays a link in the PDF) |
| `finding(A, f, n, refs)` | One finding in full: explanation, evidence, steps, SQL and documentation. |
| `findings(A, refs)` | Sections "Findings" (index, then each one) and "Checked and healthy". |
| `charts(A, o)` | Section "Charts"; returns the section, which draws the charts once it is on the page. |
| `s._draw()` | Draws the charts of the printed report once they are on the page (they measure their width). |
| `topSql(A)` | Section "Top SQL statements" with the text of the heaviest ones. |
| `referenceList(A, refs)` | the consolidated reference list; each entry links to the findings that cite it |
| `cite(f)` | A link from a reference back to a finding that cites it. |
| `facts(A)` | Section "About this report": database and report facts and analyzer notes. |
| `foot(A, o)` | Footer: disclaimer, trademarks and licence. |
| `build(analysis, o)` | Builds the report element. analysis: the dashboard payload's analysis object (already normalised by the app). |
| `root._afterAttach()` | Draws the charts after the report has been attached to the page. |
