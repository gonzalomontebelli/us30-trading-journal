# US30 Trading Journal

> **A zero-dependency, offline-first trading visualization tool for algorithmic US30 (Dow Jones) strategies.**  
> Upload your broker CSV, bot log, news calendar and optional C# strategy code — get a full analytical dashboard instantly, directly in your browser. Available in **English** and **Spanish**.

---

## Table of Contents

1. [Overview](#overview)
2. [Features](#features)
3. [How to Open It](#how-to-open-it)
4. [How It Works — Step by Step](#how-it-works--step-by-step)
   - [Step 1 — Load Data (Drag & Drop)](#step-1--load-data-drag--drop)
   - [Step 2 — CSV Trade History Parsing](#step-2--csv-trade-history-parsing)
   - [Step 3 — Bot Log Parsing](#step-3--bot-log-parsing)
   - [Step 4 — News Calendar Parsing](#step-4--news-calendar-parsing)
   - [Step 5 — C# Strategy Code Parsing](#step-5--c-strategy-code-parsing)
   - [Step 6 — Metrics & Analytics Engine](#step-6--metrics--analytics-engine)
   - [Step 7 — Charts & Visualization](#step-7--charts--visualization)
   - [Step 8 — Strategy Intelligence Panel](#step-8--strategy-intelligence-panel)
   - [Step 9 — Monte Carlo & Forward Projection](#step-9--monte-carlo--forward-projection)
   - [Step 10 — Live Trade Calculator](#step-10--live-trade-calculator)
5. [File Formats (Detailed)](#file-formats-detailed)
   - [Backtest / Trade History CSV](#backtest--trade-history-csv)
   - [Bot Log (`.txt` / `.log`)](#bot-log-txt--log)
   - [News Calendar CSV / XLSX](#news-calendar-csv--xlsx)
   - [C# Strategy Code](#c-strategy-code)
6. [Example Files Included](#example-files-included)
7. [Branch Structure](#branch-structure)
8. [Tech Stack](#tech-stack)
9. [Privacy](#privacy)
10. [Contributing](#contributing)

---

## Overview

**US30 Trading Journal** is a single-file HTML application (no server, no install, no API keys) that transforms the raw output of an algorithmic trading bot — broker export CSVs, execution logs, news calendars and source code — into a comprehensive visual dashboard.

It was built specifically for **algorithmic traders** running strategies on the **US30 (Dow Jones Industrial Average)** index, but it can ingest trade data from any instrument if the CSV format matches.

The tool ships in **two independent HTML files** — one in English (`US30-Journal_ENGLISH.html`) and one in Spanish (`US30-Journal_SPANISH.html`) — so no language setting is needed. Just open the file for your preferred language and drag in your data.

> ⚠️ **Important:** The example files in the `examples/` folder are **real backtest data** from the Quantum US30 Pepper strategy running on a 5-minute chart (2022–2026). They are provided so you can immediately test the tool and see it in action. Always upload your own files before drawing any trading conclusions.

---

## Features

| Category | What you get |
|---|---|
| **Trade analytics** | Equity curve, drawdown chart, PnL by hour/day/month/label, win rate, profit factor, R:R, best/worst trade |
| **Execution quality** | Average spread, slippage, broker latency per day — pulled directly from the bot log |
| **Monte Carlo** | 700-iteration simulation with P10/P50/P90 bands, probability of profit, worst/best scenario |
| **Forward projection** | Statistical expected PnL over 20, 50 and 100 future trades with confidence bands |
| **News calendar** | Visual monthly calendar overlaid with high/medium/low impact events correlated with trade dates |
| **Strategy intelligence** | Auto-detects spread filter, slippage control, news filter, session filter and risk management parameters from uploaded C# code |
| **Live trade calc** | Real-time P&L, distance to SL/TP, current R-multiple and progress bar while a position is open |
| **Manual entry** | Add trades by hand if you don't have a CSV |
| **Dark / Light theme** | One-click theme toggle |
| **PWA ready** | Installable on desktop or mobile (service worker + manifest included) |
| **Offline** | Works with no internet after first load (CDN libraries are cached) |

---

## How to Open It

```bash
# No build step needed. Just open the file:
open US30-Journal_ENGLISH.html   # macOS
start US30-Journal_ENGLISH.html  # Windows
xdg-open US30-Journal_ENGLISH.html  # Linux
```

Or double-click it in your file manager. The app runs entirely inside the browser.

---

## How It Works — Step by Step

### Step 1 — Load Data (Drag & Drop)

The entry point is a full-screen **drop zone** that accepts multiple files simultaneously.

```
┌─────────────────────────────────────────────────────────┐
│                                                         │
│   Drag & drop your files here  (or click to select)     │
│                                                         │
│   ✔ CSV trade history    ✔ .log / .txt bot log          │
│   ✔ News CSV / XLSX      ✔ .cs strategy code            │
│                                                         │
└─────────────────────────────────────────────────────────┘
```

Files are read with the browser's `FileReader` API — nothing leaves your machine. The app calls `inferLoadedKindsFromFiles()` to classify each file by name and extension, then routes it to the appropriate parser.

---

### Step 2 — CSV Trade History Parsing

**Function:** `parseCSV(text)`

The parser is delimiter-agnostic. It first runs `detectDelimiter()` on the header line to decide between `,`, `;` and `\t`. Headers are then normalised with `normHeader()` — this strips accents, symbols and extra spaces so that both English headers (*Entry Price*) and Spanish headers (*Precio de entrada*) are matched identically.

The parser looks for these semantic columns (in both languages):

| Logical field | English header examples | Spanish header examples |
|---|---|---|
| Entry time | `Entry Time`, `Open Time` | `Hora de apertura`, `Hora UTC` |
| Trade type | `Side`, `Type` | `Dirección de apertura`, `Tipo` |
| Lot size | `Volume`, `Quantity` | `Cantidad`, `Volumen` |
| Entry price | `Entry Price` | `Precio de entrada` |
| Close price | `Close Price` | `Precio de cierre` |
| Net P&L | `Net PnL`, `P L Net` | `Neto`, `Beneficio neto` |
| Balance | `Balance` | `Saldo` |
| Commission | `Commission` | `Comisión` |
| Pips | `Pips` | `Pips` |
| Label/Setup | `Label`, `Setup` | `Etiqueta` |

Each row becomes a **trade object** with: `id`, `type`, `lotSize`, `entryPrice`, `closePrice`, `commission`, `pips`, `pnlNet`, `balance`, `entryDate`, `closeDate`, `entryHour`, `dayOfWeek`, `dateStr`, `monthStr`, `isWin`.

> Date parsing (`parseDate`) handles at least 8 different date/time formats including ISO 8601, European `dd/mm/yyyy` and broker-specific timestamps with milliseconds.

---

### Step 3 — Bot Log Parsing

**Function:** `parseBotLog(text)`

The log parser scans the file line by line and looks for **three structured event markers** emitted by the C# bot:

```
[OPEN_CSV]    — fired when a position is opened
[CLOSE_CSV]   — fired when a position is closed
[DAY_SUMMARY] — fired at end-of-day rollup
```

Each line follows this pattern:
```
DD/MM/YYYY HH:MM:SS.mmm | Info | 📘 [CLOSE_CSV] UTC=... | MAD=... | NY=... | field1,field2,...
```

The payload (everything after the last `|`) is parsed as a mini-CSV. If a header line appears first (containing `event`), those headers are stored and reused for all subsequent data rows of the same type. Otherwise the parser falls back to a **default header array** so logs without an explicit header still work.

Extracted per `CLOSE_CSV` row:
- `slippagePts`, `closeSlippagePts` — open and close execution slippage
- `spreadAtEntry`, `spreadAtCloseSend`, `spreadAtCloseFill` — spread at three points
- `latencyMs` — broker round-trip latency
- `resultR` — result expressed in R-multiples
- `durationMin` — trade duration in minutes
- `netProfit` — net result

Extracted per `DAY_SUMMARY` row:
- `openCount`, `closeCount`, `netProfit`, `grossProfit`
- `avgSlippagePts`, `avgSpreadAtEntry`, `avgSpreadAtClose`, `avgLatencyMs`

This data is **cross-joined with the trade CSV by date** in `buildStrategyIntel()` to produce enriched day-level statistics.

---

### Step 4 — News Calendar Parsing

**Function:** `parseNewsCalendar(text)` / `parseNewsFromRows(rows)` / `parseNewsWorkbook(buffer)`

The tool accepts news in **two formats**:

**CSV format** — auto-detects columns for date, time, event name and impact level:
```csv
Start,Name,Impact
2024-01-15 13:30,CPI (YoY),HIGH
2024-01-17 14:45,Retail Sales,MEDIUM
```

**Excel (XLSX) format** — parsed with the SheetJS library. All sheets are scanned and merged. The parser auto-detects the header row by scoring how many column names match known keywords (`date`, `hora`, `event`, `impact`, etc.).

Impact classification is automatic: if the event name or impact column contains keywords like `FOMC`, `CPI`, `NFP`, `powell`, `fed`, `inflation` the event is promoted to **high impact** regardless of what the column says.

Events are stored by date and overlaid on the **monthly trade calendar** so you can visually correlate trade days with macro events.

---

### Step 5 — C# Strategy Code Parsing

**Function:** `parseCodeContext(text)`

When a `.cs`, `.mq4` or `.mq5` file is dropped, the parser scans the source code (up to 120 KB) for **feature flags** and **parameter values**:

Detected features:
- Spread control (`spread`, `maxSpread`, `minSpread`)
- Slippage control (`slippage`, `slip`)
- Risk management (`risk`, `riskPercent`, `lot`)
- News filter (`news`, `calendar`, `fomc`, `cpi`, `nfp`)
- Session filter (`london`, `new york`, `ny`, `session`)

Parameter extraction uses a regex to find `name = numeric_value` pairs where the name matches common trading parameter keywords. Up to 8 parameters are surfaced in the **Strategy Intelligence** panel.

---

### Step 6 — Metrics & Analytics Engine

**Function:** `calcMetrics(trades)`

All metrics are computed in a single pass over the sorted trade array:

| Metric | Formula |
|---|---|
| **Win Rate** | `wins / total × 100` |
| **Profit Factor** | `sum(winning PnL) / abs(sum(losing PnL))` |
| **R:R** | `avgWin / abs(avgLoss)` |
| **Max Drawdown** | Running peak-to-trough on the equity curve |
| **Equity curve** | Cumulative PnL from initial balance (read from CSV balance column or defaulted to $10,000) |
| **By Hour** | PnL and WR grouped by `entryHour` (0–23) |
| **By Day of Week** | PnL and WR for Mon–Fri |
| **By Month** | PnL grouped by `YYYY-MM` |
| **By Label/Setup** | PnL, WR and count grouped by the `label` field |
| **Win/Lose streak** | Longest consecutive win and loss sequences |
| **Best / Worst trade** | Min/max `pnlNet` records |

---

### Step 7 — Charts & Visualization

All charts are rendered with **Recharts** (React wrapper over D3). The main visualisation tabs are:

- **Dashboard** — headline KPIs (Total PnL, WR%, PF, Max DD, R:R, total trades, commissions)
- **Equity Curve** — area chart with the drawdown curve below it
- **Analysis** — bar charts for PnL by hour, day, month, and label/setup
- **Trades** — paginated table with all trades, filterable by date range and trade type
- **Strategy Intel** — enriched panel combining log + news + code data (see Step 8)
- **Add** — manual trade entry form
- **Live** — real-time open position calculator

---

### Step 8 — Strategy Intelligence Panel

**Function:** `buildStrategyIntel(trades, metrics, ctx)`

This is the diagnostic engine. It takes the full trade history, computed metrics, the parsed log, news and code objects and produces:

**Alerts** — tiered warnings (high / medium):
- Win rate in red zone (< 35%) or yellow zone (35–39%)
- 2-month rolling WR below breakeven
- Profit factor below 1.2
- Max drawdown exceeding −25%
- Average spread above 5 pts
- 10+ consecutive days with slippage > 30 pts
- Recent 10-day PnL negative streak

**Tips** — actionable suggestions based on worst day of week, worst entry hour, current R:R, spread level and upcoming high-impact news.

**Status score** — composite score used to classify the strategy as `Strong`, `Stable`, `Caution` or `Critical`.

**Merged day table** — per-day view combining CSV trade data with log execution data (spread, slippage, latency), shown as a chart and table in the panel.

---

### Step 9 — Monte Carlo & Forward Projection

**Monte Carlo — Function:** `buildMonteCarlo(trades, iterations=700)`

Uses a seeded linear congruential RNG (seed derived from trade PnL values so results are reproducible across sessions) to run 700 equity simulations of up to 260 steps, randomly sampling from the actual historical PnL distribution. Output:
- P5, P25, P50, P75, P95 final equity percentiles
- Probability of finishing positive
- Best and worst simulated outcome
- Percentile band curve (P10/P50/P90 at each step)

**Forward Projection — Function:** `buildForwardProjection(trades, metrics)`

Fits a normal distribution to the per-trade PnL series (mean and standard deviation). Uses the Central Limit Theorem to compute expected outcomes and 80% confidence intervals (P10/P90) for 20, 50 and 100 future trades, plus a monthly estimate based on the observed trades-per-day rate.

---

### Step 10 — Live Trade Calculator

A real-time calculator (no data upload required) for an open US30 position:

- Enter: trade type (Buy/Sell), lots, entry price, stop loss, take profit, current price
- Displays: estimated unrealised P&L, points gained/lost, distance to SL, distance to TP, current R-multiple, and a TP progress bar
- A button opens a live US30 price quote in a new tab

---

## File Formats (Detailed)

### Backtest / Trade History CSV

The broker export from **cTrader** (or compatible platforms). The parser handles **comma, semicolon or tab** delimiters and both **English and Spanish** column headers.

**Minimum required columns:** entry time, trade type (Buy/Sell), net PnL.  
All other columns are optional but improve the analysis.

**Example header (Spanish, cTrader format):**
```
"Etiqueta","Hora de entrada (UTC+1)","Símbolo","Cantidad","Volumen","Tipo",
"Precio de entrada","Comisión del bróker","Swaps","Precio de cierre",
"Hora de cierre (UTC+1)","$ neto","Pips","$ bruto","Saldo $","ID"
```

**Example row:**
```
"LONDON_1B1S","03/01/2022 15:47:05.785","US30","0.70 Lotes","0.70 Indices",
"Sell","36397.5","0.00","0.00","36272.4","03/01/2022 15:50:20.006",
"87.57","125.1","87.57","4 087.57","2"
```

**Filename convention used in this project:**
```
YYYY-MM-DD_HH-MM-SS_History_-_<BotName>__<Symbol>__<TF>__<params>.csv
```
Example: `2026-03-08_13-27-03_History_-_Quantum_us30pepper__US30__m5__True__True__0__1__61_5__122_5__9__15__7__.csv`

The filename encodes: export date, bot name, symbol (`US30`), timeframe (`m5`), and key parameters (SL `61.5`, TP `122.5`, session hours `9–15`, `7` trading days filter).

---

### Bot Log (`.txt` / `.log`)

Plain-text log emitted by the C# cTrader robot. Each line follows this structure:

```
DD/MM/YYYY HH:MM:SS.mmm | Level | Message
```

Three special structured lines are parsed by the journal:

**`[OPEN_CSV]`** — trade open event:
```
03/01/2022 14:47:05.785 | Info | 📘 [OPEN_CSV] UTC=2022-01-03T14:47:05 | MAD=... | NY=... |
  trade_open,2022-01-03,"LONDON_1B1S","Sell",1,36397.5,36399.9,...,2.4,96.596,615,1225,48
```

**`[CLOSE_CSV]`** — trade close event (most data-rich line):
```
03/01/2022 14:50:20.006 | Info | 📘 [CLOSE_CSV] UTC=... |
  trade_close,2022-01-03,"LONDON_1B1S","Sell",1,"TakeProfit","TP",
  36274.7,...,slippagePts=0,...,spreadAtEntry=2.4,spreadAtCloseFill=2.4,
  latencyMs=96.596,...,resultR=1.824,durationMin=3.24,"London",87.57,87.57
```

**`[DAY_SUMMARY]`** — end-of-day rollup:
```
03/01/2022 21:55:10.159 | Info | 📘 [DAY_SUMMARY] UTC=... |
  day_summary,2022-01-03,1,1,87.57,87.57,0,0,2.4,2.4,97
```
Fields: `event, tradingDay, openCount, closeCount, netProfit, grossProfit, avgSlippagePts, avgSlippageSigned, avgSpreadAtEntry, avgSpreadAtClose, avgLatencyMs`

The log also optionally emits:
```
Spread(pips)=4.8    ← captured at bot start for reference
```

> **Note for bot developers:** your C# robot must emit these structured lines to `Print()` during `OnStart()` (headers), and after each trade open/close event and at end-of-day. See `examples/code/QuantumUS30_strategy_example.cs` for a reference implementation.

---

### News Calendar CSV / XLSX

A calendar of macroeconomic events with at minimum a **date** and **event name**. An **impact** column is optional — the parser infers impact from event names automatically.

**Minimum CSV format:**
```csv
Start,Name,Impact
2024-01-15 13:30,CPI (YoY),HIGH
2024-01-17 14:45,Retail Sales,MEDIUM
2024-01-26 15:00,PCE Price Index,HIGH
```

**Accepted column name variants:**

| Field | Accepted names |
|---|---|
| Date | `Start`, `Date`, `Fecha`, `Datetime`, `Timestamp`, `Day`, `Dia` |
| Time | `Time`, `Hora` |
| Event | `Name`, `Event`, `Evento`, `News`, `Titulo`, `Title`, `Descripcion` |
| Impact | `Impact`, `Impacto`, `Importance`, `Importancia`, `Priority` |

**Impact auto-classification:** if the event name or impact column contains `FOMC`, `CPI`, `NFP`, `powell`, `fed`, `inflation`, `rates` → classified as **High** regardless of column value.

**Excel (XLSX):** any workbook with one or more sheets in the above format. All sheets are merged and deduplicated.

---

### C# Strategy Code

A `.cs` file from a cTrader cBot, or a `.mq4`/`.mq5` file from MetaTrader. The parser reads up to 120 KB of source code and extracts:

- **Feature flags:** detects patterns like `spread`, `slippage`, `risk`, `news`, `calendar`, `london`, `session`
- **Parameters:** finds lines matching `ParameterName = numericValue` where the name matches risk/spread/slippage/session keywords

This data populates the **Strategy Intelligence** panel with a summary of what filters and controls your bot implements — useful for quickly understanding an unfamiliar strategy or reviewing your own.

---

## Example Files Included

> 🚨 **It is strongly recommended to upload all four example files together** when first exploring the tool. The combination of backtest + log + news + code activates all panels including Strategy Intelligence, execution quality metrics and the news calendar overlay.

```
examples/
├── backtest/
│   └── backtest_Quantum_US30_example.csv
│       Real cTrader export — Quantum US30 Pepper strategy
│       Symbol: US30 | Timeframe: M5 | Period: Jan 2022 – Mar 2026
│       ~1,500 trades | SL=61.5pts | TP=122.5pts | Session: London 9h–15h NY
│
├── log/
│   └── bot_log_example.txt
│       Real execution log from the same backtest
│       Contains [OPEN_CSV], [CLOSE_CSV] and [DAY_SUMMARY] events
│       Includes spread, slippage and latency data per trade
│
├── news/
│   └── news_calendar_example.csv
│       US economic calendar (2017–2026)
│       Fields: Start datetime, Event name, Impact (HIGH/MEDIUM/LOW)
│       ~11,000 events covering FOMC, CPI, NFP, PMI, GDP and more
│
└── code/
    └── QuantumUS30_strategy_example.cs
        Reference C# skeleton showing the parameter and log format
        expected by the journal's Strategy Intelligence parser
        Upload alongside the backtest to activate the code panel
```

---

## Branch Structure

```
main              ← Stable, production-ready releases
│
├── develop       ← Integration branch for new features
│   │
│   ├── feature/english-version     ← EN language file development
│   ├── feature/spanish-version     ← ES language file development
│   ├── feature/monte-carlo         ← Monte Carlo / projection engine
│   ├── feature/strategy-intel      ← Strategy Intelligence panel
│   └── feature/log-parser          ← Bot log [CSV] parser improvements
│
├── docs          ← README, screenshots, documentation only
└── examples      ← Example data files (backtest, log, news, code)
```

**Workflow:**
1. All new work goes into a `feature/*` branch off `develop`
2. Feature branches are merged into `develop` via Pull Request
3. When `develop` is stable, it is merged into `main` and tagged with a version (`v1.x.x`)
4. The `docs` branch only receives documentation commits and is periodically merged into `main`

---

## Tech Stack

| Library | Version | Purpose |
|---|---|---|
| React | 18 | UI component model and state management |
| ReactDOM | 18 | DOM rendering |
| Recharts | 2.12.7 | All charts (area, bar, line, reference lines) |
| Babel Standalone | latest | In-browser JSX transpilation |
| SheetJS (XLSX) | 0.18.5 | Excel file parsing for news calendars |
| PropTypes | 15 | Runtime prop validation |

No build step. No Node.js. No bundler. Everything runs in the browser via CDN imports.

Local storage keys:
- `us30_journal_trades_v1` — saved trade list
- `us30_journal_context_v1` — saved context (log, news, code) metadata
- `us30_journal_theme_v1` — dark/light theme preference

---

## Privacy

**All processing happens locally in your browser.** No trade data, log files, news files or strategy code is ever transmitted to any server. The only network requests are the initial CDN loads for React, Recharts, SheetJS and Babel — all of which can be self-hosted if you need fully offline operation.

---

## Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/my-improvement`
3. Make your changes to the appropriate HTML file(s)
4. Test by opening the file directly in a browser and dragging in the example files
5. Submit a Pull Request to `develop` with a clear description of the change

When adding features that affect both language versions, update **both** `US30-Journal_ENGLISH.html` and `US30-Journal_SPANISH.html`.

---

*Built for algorithmic traders who want insights, not overhead.*
