# SI One-Line Analyzer — Priority 2 Tool-Stack Specification

**Module 1: One-Line Ingestion & SI Analysis Engine**  
**Author:** Jeffery Scott Olfert  
**Status:** Engineering specification for the SI-native C#/.NET tool stack  
**Companion design:** Hercx 100 MW AI-era data center (`studies/`, `src/Hercx.PowerSim/`, `diagrams/`)  
**Disclaimer:** Reference / educational specification. Not a PE-stamped calculation engine, not a substitute for ETAP or SKM issued-for-construction studies, and not an NFPA 70E arc-flash label package.

## 1. Purpose

Jeff walks into a client as an outside principal. The client has a one-line: sometimes a PDF, sometimes a CAD export, sometimes a JSON netlist from a previous consultant. The meeting is short. The question is always the same: **does this plant actually carry the load, survive N-1, and interrupt the fault?**

Legacy workflow: import the drawing into ETAP or SKM by hand, rebuild the netlist, wait days, print a binder. That workflow still owns the stamp. It does not own the first five minutes.

Module 1 is the SI-native C#/.NET engine that:

1. Ingests the client one-line (PDF / SVG / JSON).
2. Binds it to a canonical bus-branch graph.
3. Runs IEEE 141 load flow, ANSI C37.010 / IEC 60909 fault and AIC checks, and IEEE 1584 / NFPA 70E validation gates.
4. Stress-tests AI training-cluster ramps and N-1 cases for 100+ kW liquid-cooled racks, where older IT examples do not apply.
5. Emits a **five-minute executive discrepancy brief**.

The physics of power has not changed. The engine does not invent new circuit laws. It applies Superintelligence to ingestion, discrepancy detection, and iteration speed, and it applies 20 years of C#/.NET practice to typed models, tests, and reproducible runs.

The reference plant this engine must round-trip without loss is the repository design: dual 230 kV, 2 × 125 MVA, 34.5 kV 4-to-make-3, 415 V IT, 480 V mechanical, 48 V DC racks. Bus ids such as `BUS-UTIL-A`, `BUS-MV-1`, `BUS-LV-IT`, `BUS-PDU`, `BUS-LV-MECH`, and `BUS-48VDC` are the canonical names.

## 2. Scope of Module 1

**In scope**

- Ingestion of PDF one-lines, SVG one-lines, and JSON netlists
- Canonical C# bus-branch graph, serializable to the same shape as `studies/model/*.json`
- Balanced AC load flow (IEEE 141 planning)
- Short-circuit and AIC (ANSI C37.010 destination, IEC 60909 planning screen as used by `studies/run_study.py`)
- IEEE 1584 / NFPA 70E validation workflow, including explicit incomplete-data gates
- AI training ramp and N-1 stress cases for 100+ kW liquid-cooled racks
- Five-minute executive discrepancy brief (Markdown + JSON)

**Out of scope for Module 1**

- PE stamp, utility interconnection filing, relay vendor setting files
- Full unbalanced Newton-Raphson EMT / harmonics engine
- Live SCADA control (that remains `Hercx.PowerSim` and the client EMS)
- Automatic drawing markup back into the client CAD source

Module 2 (later) may add live Modbus / IEC 61850 binding to `Hercx.PowerSim` telemetry. Module 1 must already use the same bus and device ids so that join is possible.

## 3. Users and operating picture

| User | Need |
| --- | --- |
| Outside principal (Jeff) | Walk in, ingest, brief in five minutes |
| Client electrical engineer | See every discrepancy tied to a bus, a rating, and a standard |
| Client executive | One page: pass / fail / unknown, money-and-schedule risks |
| AHJ / utility reviewer | Trace from brief → study case → model impedance |

Operating picture: laptop, client conference room, projector. Input is whatever file they can email. Output is a brief they can read before the coffee cools, plus a model the commercial study can import later.

## 4. Ingestion pipeline

### 4.1 Inputs

| Format | Typical source | Parser responsibility |
| --- | --- | --- |
| PDF | Issued one-line, utility exhibit | Page raster + vector extract; symbol detection; OCR of ratings |
| SVG | Publication drawing (`diagrams/single-line-diagram.svg`) | Parse groups, text, and connectivity; prefer SVG when both PDF and SVG exist |
| JSON netlist | Prior study, BIM export, this repo’s `studies/model/*.json` | Schema validate; this is the golden path |

A sidecar CSV of equipment ratings is accepted when the drawing is silent. Missing ratings become **Unknown** discrepancies, never silent defaults, except for documented planning defaults listed in §4.4.

### 4.2 Pipeline stages

```
[file] → DetectFormat → ExtractPrimitives → ClassifySymbols
      → BindTextToSymbols → InferConnectivity → CanonicalGraph
      → SchemaValidate → HumanConfirm (optional) → Analysis
```

1. **DetectFormat.** Extension plus magic bytes. Reject encrypted PDFs with a brief line, not a crash.
2. **ExtractPrimitives.** PDF: vectors, text runs, images. SVG: elements, transforms, text. JSON: objects.
3. **ClassifySymbols.** Breaker (52), transformer, bus, generator, UPS, STS, PDU, rack, CDU, BESS. Use a vision+OCR model for PDF; use SVG class/text for SVG; use JSON types for JSON.
4. **BindTextToSymbols.** “T1 · 125 MVA · Z=10.5%” binds to the transformer symbol. Unbound text is listed in the brief as unread annotations.
5. **InferConnectivity.** Geometric adjacency on drawings; explicit `fromBus`/`toBus` on JSON. Ambiguous ties (the 4-to-make-3 ring) require either explicit ties or a human confirm click.
6. **CanonicalGraph.** Emit the C# graph in §5.
7. **SchemaValidate.** Required fields, unique ids, dangling branches, voltage mismatches across a closed breaker.
8. **HumanConfirm.** Optional UI: overlay extracted graph on the drawing. Jeff confirms T1/T2 and the four MV buses before analysis if confidence < 0.85.

### 4.3 Confidence and provenance

Every extracted object carries:

- `source`: file name, page, bounding box or JSON path
- `confidence`: 0–1
- `extractor`: `json` | `svg` | `pdf-vector` | `pdf-ocr` | `human`

The brief must show provenance for every FAIL. A 40 kA AIC that came from OCR of a blurry PDF is not the same fact as a 40 kA AIC from `buses.json`.

### 4.4 Planning defaults (explicit, logged)

Defaults apply only when the drawing is silent **and** the operator accepts defaults:

| Quantity | Default | Reason |
| --- | --- | --- |
| System base | 100 MVA | Matches this repo |
| Frequency | 60 Hz | Matches this repo |
| Voltage band | 0.95–1.05 pu | ANSI C84.1 Range A planning, as in the load-flow report |
| MV AIC if unlabeled | none — Unknown | Never invent AIC |
| Transformer Z% if unlabeled | none — Unknown | Never invent Z% |

### 4.5 Golden-path acceptance

Ingest `diagrams/single-line-diagram.svg` plus `studies/model/*.json` and recover:

- Dual 230 kV feeds, 10,000 / 9,500 MVA
- T1/T2 125 MVA, Z = 10.5%, tap 1.025
- `BUS-MV-1`…`BUS-MV-4` at 40 kA
- 36 × 3.25 MW gensets, 20 MW / 40 MWh BESS
- 40 × 3.0 MVA IT transformers to 415 V
- 8 × 2.5 MVA mechanical transformers to 480 V
- 120 kW racks, `BUS-48VDC`

JSON round-trip of `studies/model/` must be byte-stable on ids and ratings.

## 5. Canonical C#/.NET bus-branch graph schema

Target: .NET 8, nullable enabled, warnings as errors, same discipline as `Hercx.PowerSim`.

### 5.1 Assemblies

| Assembly | Role |
| --- | --- |
| `Hercx.OneLine.Model` | Graph types, JSON converters |
| `Hercx.OneLine.Ingest` | PDF / SVG / JSON parsers |
| `Hercx.OneLine.Study` | Load flow, short circuit, AIC, arc-flash gates |
| `Hercx.OneLine.Stress` | Ramp and N-1 cases for AI racks |
| `Hercx.OneLine.Brief` | Five-minute brief renderer |
| `Hercx.OneLine.Cli` | `hercx-oneline analyze <path>` |

### 5.2 Core types

```csharp
public sealed class OneLineGraph
{
    public required string Project { get; init; }
    public required double SystemBaseMva { get; init; } // 100.0
    public required double FrequencyHz { get; init; }   // 60.0
    public required IReadOnlyList<Bus> Buses { get; init; }
    public required IReadOnlyList<Branch> Branches { get; init; }
    public required IReadOnlyList<Source> Sources { get; init; }
    public required IReadOnlyList<Load> Loads { get; init; }
    public required IReadOnlyList<ProtectiveDevice> Devices { get; init; }
}

public sealed class Bus
{
    public required string Id { get; init; }          // BUS-MV-1
    public required string Name { get; init; }
    public required double NominalKv { get; init; }
    public required BusKind Kind { get; init; }       // Slack, Pq, Pv, Dc
    public required double AicKa { get; init; }
    public required GroundingKind Grounding { get; init; }
    public double? FaultMva3ph { get; init; }
    public double? Xr { get; init; }
    public Provenance Provenance { get; init; }
}

public sealed class Branch
{
    public required string Id { get; init; }          // T1, UG-UTIL-A, LV-BUSWAY-IT
    public required string FromBus { get; init; }
    public required string ToBus { get; init; }
    public required BranchKind Kind { get; init; }    // Transformer, Cable, Busway, Breaker
    public double? RatedMva { get; init; }
    public double? ZPct { get; init; }
    public double? Xr { get; init; }
    public double? TapPu { get; init; }
    public double? AmpacityA { get; init; }
    public double? LengthKm { get; init; }
    public int Quantity { get; init; } = 1;
    public Provenance Provenance { get; init; }
}
```

`Source` covers utility equivalents, `GEN-FARM`, and `BESS-PCS`. `Load` covers `IT-HALL-*`, `MECH-*`, `HOUSE`, and `GPU-48V-EQ` with the same `kind` strings as `loads.json` so the DC equivalent can be excluded from AC load flow exactly as `run_study.py` does today.

### 5.3 Identity rules

- Bus ids are uppercase tokens with hyphens: `BUS-UTIL-A`.
- Device ids match the simulator where they exist: `52-U-A`, `52-T1-S`, `87T-T1`, `51-MV-1`, `ATS-MV`.
- A client id that cannot be mapped is kept as `CLIENT:<original>` and listed in the brief. Silent renaming is forbidden.

### 5.4 Serialization

JSON property names match `studies/model/*.json` (`nominalKv`, `faultMva3ph`, `zPct`, `tapPu`, `pMw`). Module 1 must load the existing five model files without a conversion script.

## 6. IEEE 141 load flow

### 6.1 Method

Planning load flow per IEEE 141:

- Per-unit on 100 MVA
- Slack buses at the utility interconnects (`BUS-UTIL-A`, `BUS-UTIL-B`)
- Transformer drop from Z% and tap
- Cable / busway drop from R/X and length
- Aggregate IT transformers and mechanical transformers by `quantity`
- Report bus V pu, branch and transformer loading %, losses, facility MW, PUE

The first implementation may wrap the transparent radial method already proven in `studies/run_study.py`. A later implementation may add Newton-Raphson. Either way, the reference cases in §6.3 must match the published reports within the tolerances below.

### 6.2 Cases (minimum)

| Case id | Intent |
| --- | --- |
| `normal` | Dual utility, T1/T2 split, four MV buses |
| `n1-utility-a` | Feed A open |
| `n1-utility-b` | Feed B open |
| `n1-t1` | T1 out |
| `n1-t2` | T2 out |
| `n1-mv-bus` | Each of the four MV buses isolated, four runs |
| `cdu-pump-trip` | N+1 cooling pump |
| `ai-ramp-plus-18mw` | IT 118 MW, mechanical follow, BESS dispatch recorded |

### 6.3 Acceptance against this repository

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Normal PUE | 1.185 | ±0.005 |
| Normal losses | 1.510 MW | ±0.02 MW |
| `n1-t1` T2 loading | 97.4% | ±0.5 pt |
| Normal `BUS-MV-1` | 1.0305 pu | ±0.005 pu |
| Normal `BUS-PDU` | 0.9929 pu | ±0.005 pu |
| `n1-utility-a` `BUS-PDU` | 0.9763 pu | ±0.005 pu |
| `LV-BUSWAY-IT` normal loading | 88.7% | ±0.5 pt |

Voltage FAIL if any MV/LV bus is outside 0.95–1.05 pu. Loading FAIL if any transformer exceeds 100% on an N-1 case. The CLI exits non-zero on FAIL, matching `run_study.py`.

### 6.4 PUE boundary

The brief must state whether losses are included. Study PUE ≈ 1.185 includes losses. Simulator PUE ≈ 1.170 does not. Mixing those numbers is a discrepancy.

## 7. Fault, AIC, and ANSI C37.010

### 7.1 Planning screen (required)

Match `studies/methodology.md`:

- Thevenin Z1 at each bus from utility fault MVA, cable Z, transformer Z%, generator Xd''
- `I_3φ = I_base / |Z1|`
- SLG with `Z2 = Z1`, `Z0 = 0.9 Z1` unless the graph carries explicit Z0
- IEC 60909 κ peak factor
- Compare symmetrical kA to AIC; compare peak to 2.6 × AIC planning margin

Reference MV duty: **32.10 kA** at `BUS-MV-1` against **40 kA** AIC. Reference IT LV duty: **70.67 kA** against **100 kA**.

### 7.2 ANSI C37.010 (required destination)

ANSI C37.010 interrupting duty uses contact parting time and local/remote generation multiplying factors. Module 1 shall:

1. Compute the ANSI E/X current.
2. Apply the multiplying factor from X/R and breaker parting time (default 3-cycle MV, 5-cycle LV if unlabeled — logged as default).
3. Report both the IEC planning screen and the ANSI duty.
4. FAIL AIC on the **more conservative** of the two.

If parting time is unknown, the brief marks ANSI duty **Unknown** and still reports the IEC screen. Unknown is not PASS.

### 7.3 `BUS-48VDC`

Report per-rack DC prospective current through the current-limited shelf, not a plant-wide AC fault. Reference: 20.83 kA, 50 kA AIC, 58.3% margin. The brief must carry that sentence so a reviewer does not compare 20.83 kA to a 100 MW DC bus.

## 8. IEEE 1584 / NFPA 70E validation

Module 1 does not print labels. It **validates whether labeling is possible** and computes incident energy when inputs exist.

### 8.1 Required inputs per equipment location

- Bolted fault current (from §7)
- Protective device clearing time (from coordination model or client TCC)
- Working distance, electrode configuration, enclosure size (IEEE 1584)
- System voltage
- Equipment class (switchgear, panel, MCC, busway tap-off)

### 8.2 Gates

| Gate | Result if missing |
| --- | --- |
| Fault current | Cannot start 1584 — Unknown |
| Clearing time | Cannot start 1584 — Unknown |
| Working distance / configuration | Use IEEE 1584 defaults only if operator accepts; else Unknown |
| Coordination study | NFPA 70E step 3 incomplete |

### 8.3 Workflow (must match the coordination note)

1. Freeze the model.
2. Run bolted fault duty.
3. Apply clearing times.
4. Compute incident energy and arc-flash boundary per IEEE 1584.
5. State labeling status: **Ready to label** / **Not labeled — missing inputs** / **FAIL — incident energy exceeds PPE category assumed by client**.

The current repository stops at steps 1–3. Module 1 implements steps 1–4 as software gates and refuses to emit “PASS 70E” when step 4 is Unknown.

### 8.4 Output per location

- Incident energy (cal/cm²)
- Arc-flash boundary
- Limited / restricted approach (NFPA 70E tables, voltage-based)
- PPE category recommendation
- Provenance of clearing time

## 9. AI training-cluster ramp and N-1 stress tests

Standards and textbooks still assume IT loads that look like enterprise halls. 100+ kW liquid-cooled racks change the stress:

- Per-rack 120 kW at 48 V = 2,500 A DC
- Hall ramp of +18 MW in seconds (the simulator’s `AiTrainingSpike`)
- Cooling electrical follow (+2.4 MW mechanical in the simulator)
- Busway loading already 88.7% at 100 MW
- UPS catcher margin, BESS energy, LTC delay

### 9.1 Ramp case `ai-ramp-plus-18mw`

| Quantity | Value |
| --- | --- |
| IT | 100 → 118 MW |
| Mechanical | +2.4 MW |
| BESS | dispatch up to 20 MW ramp smoothing |
| Duration | 5-minute forecast horizon, 1-second twin ticks optional |
| Watch | `BUS-MV-1` voltage, T1/T2 loading, `LV-BUSWAY-IT` loading, UPS load, BESS SoC, CDU capacity |

FAIL if:

- Any MV/LV bus leaves 0.95–1.05 pu without BESS (record both with and without BESS)
- T1 or T2 exceeds 100%
- Busway exceeds 100% ampacity
- BESS energy cannot support the ramp for the genset start window (~12 s in the simulator: 8 s crank + 4 s sync)
- Cooling electrical capacity is below the follow load

### 9.2 N-1 matrix for liquid-cooled halls

Run the §6.2 N-1 cases **at 100 MW and at 118 MW**. A plant that passes N-1 at design load and fails at training peak is not concurrently maintainable during a job.

Additional cases:

- `n1-cdu-pump` at 118 MW IT (thermal follow is mandatory)
- `n1-it-xfmr` (one 3.0 MVA unit out; hall N+1)
- `n1-ups-path` (UPS-A out; STS on B)
- `n1-bess` during ramp (BESS unavailable; voltage sag recorded)

### 9.3 Rack schedule check

If rack kW × count ≠ IT hall MW within 1%, FAIL. If any rack on a liquid-cooled hall is still scheduled at ≤ 20 kW without an explicit exception, WARN. Reference: 208 × 120 kW per 25 MW hall; SVG planning total 834 racks ≈ 100 MW.

## 10. Five-minute executive discrepancy brief

### 10.1 Time budget

| Minute | Work |
| --- | --- |
| 0–1 | Ingest and bind; list unread annotations |
| 1–3 | Load flow + fault/AIC + ramp/N-1 |
| 3–4 | 1584 / 70E gates |
| 4–5 | Render brief |

If ingestion confidence is low, minute 5 is a confirm overlay, not a fake PASS.

### 10.2 Brief structure (Markdown, one to three pages)

1. **Header.** Client, file, date, engine version, disclaimer.
2. **Verdict.** PASS / FAIL / UNKNOWN, one sentence.
3. **Plant snapshot.** IT MW, facility MW, PUE with boundary, utility fault MVA, T1/T2 rating.
4. **Top discrepancies.** Max 10, each with severity, bus or device id, measured vs limit, provenance.
5. **N-1 table.** Case, min V pu, max transformer loading, AIC worst margin.
6. **Ramp table.** With and without BESS.
7. **70E status.** Ready / Not labeled / FAIL.
8. **Unknowns.** Missing Z%, missing AIC, missing clearing times.
9. **Recommended next study.** What ETAP/SKM still must stamp.

### 10.3 Example discrepancy lines (this design, healthy)

These are illustrations of tone, not findings against the reference plant:

- `INFO BUS-MV-1 AIC margin 19.8% — tightest MV margin; re-check if T1/T2 Z% drops.`
- `INFO T2 n1-t1 loading 97.4% — N+1 holds with 2.6 points of margin.`
- `INFO LV-BUSWAY-IT 88.7% — restack headroom is limited.`
- `UNKNOWN IEEE 1584 — clearing times not in client package; labeling blocked.`

### 10.4 JSON brief

Machine-readable twin of the Markdown brief for CI. Schema includes `verdict`, `discrepancies[]`, `cases[]`, `arcFlash[]`, `unknowns[]`.

## 11. CLI and CI

```bash
hercx-oneline analyze diagrams/single-line-diagram.svg \
  --model studies/model \
  --out studies/reports/si-brief.md

hercx-oneline analyze client-oneline.pdf --confirm
```

CI for this repository, once Module 1 exists:

1. `python3 studies/run_study.py` (existing)
2. `dotnet test Hercx.PowerSim.sln` (existing)
3. `dotnet test` on the one-line assemblies
4. Golden ingest of SVG + JSON model
5. Brief verdict PASS on the reference plant, with 70E status **Not labeled** until clearing-time data is added

## 12. Non-functional requirements

| Requirement | Target |
| --- | --- |
| Reference JSON analysis | < 5 s on a laptop |
| SVG ingest | < 30 s |
| PDF ingest | < 2 min for a 1–3 page one-line |
| Brief render | < 2 s |
| Reproducibility | Same inputs → same verdict and metrics within tolerance |
| Audit | Every FAIL cites bus id, limit, standard, provenance |
| Security | Client drawings stay on the laptop; no upload required |

## 13. Relationship to ETAP / SKM

ETAP and SKM remain the commercial engines of record for utilities and AHJs. Module 1 is the SI-native front end:

- Faster ingest
- Canonical graph in git
- Planning screen and discrepancy brief
- Export of the canonical JSON (and later a commercial-tool import) for the stamped study

The engine never claims a stamp. The brief footer repeats the honest engineering note.

## 14. Implementation order

1. Canonical model + JSON ingest of `studies/model/`
2. Load flow and short circuit with §6.3 / §7 acceptance
3. Brief renderer
4. SVG ingest of `diagrams/single-line-diagram.svg`
5. Ramp and N-1 stress pack
6. IEEE 1584 gates
7. PDF ingest
8. ANSI C37.010 multiplying factors

Do not start PDF vision work before the JSON golden path matches the published reports. The physics checks are the product. Ingestion is how the physics gets a client drawing.

## 15. Honest engineering note

This specification describes a planning and discrepancy engine. It is not a PE-stamped study tool, not an arc-flash labeling authority, and not a utility interconnection package. Issued-for-construction work still belongs in ETAP or SKM under a licensed engineer of record. IEEE 1584 labeling still requires a frozen model, real clearing times, and field verification.
