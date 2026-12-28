# 100 MW AI-Era Data Center Power Design

**Portfolio reference design by Jeffery Scott Olfert**  
B.S. Electrical & Computer Engineering, Oregon State University, 1997 · Oregon State Power Lab · Principal Software Engineer & Architect, C#/.NET · Founder & CTO, Hercx Super Intelligence, LLC · Harvard Business Analytics Program, with Distinction, 2021

This repository is a concrete, runnable design for a **100 MW AI training data center**: from dual 230 kV utility interconnects down to 48 V DC GPU shelves and liquid-cooling electrical feeds. It is aimed at a **Super Intelligence Assistant Power Designer** / **Data Center Power Systems & Automation Engineer** role — someone who can read a one-line, defend a load-flow, write the EPMS, and keep the plant improving after commissioning.

> **Core thesis.** The physics of power has not changed. The breakthrough is applying Superintelligence to make the electrical design better, combined with 20 years of iterative agile engineering that traditional power engineering workflows lack.

**Companion playbook:** [**Super Intelligence Power** — *A Playbook for Designing AI Data Centers with Superintelligence*](book/README.md) · [outline](book/OUTLINE.md)

## Honest engineering note

This is a **reference / portfolio design and simulation**. It is not a PE-stamped construction drawing set, interconnection agreement, or NFPA 70E arc-flash label package. Impedances, ratings, and sequences are realistic enough to teach and to test software against; issued-for-construction work still belongs in ETAP or SKM under a licensed engineer of record.

## What is in the box

| Artifact | Path |
| --- | --- |
| Publication SVG one-line | [`diagrams/single-line-diagram.svg`](diagrams/single-line-diagram.svg) |
| Mermaid one-line | [`diagrams/single-line-diagram.md`](diagrams/single-line-diagram.md) |
| Study model + runner | [`studies/`](studies/) |
| Load-flow / short-circuit / coordination reports | [`studies/reports/`](studies/reports/) |
| C#/.NET 8 SCADA / EPMS simulator | [`src/Hercx.PowerSim/`](src/Hercx.PowerSim/) |
| xUnit suite | [`tests/Hercx.PowerSim.Tests/`](tests/Hercx.PowerSim.Tests/) |
| Digital twin dashboard | [`dashboard/index.html`](dashboard/index.html) |
| Playbook (12 chapters) | [`book/README.md`](book/README.md) |
| Playbook outline | [`book/OUTLINE.md`](book/OUTLINE.md) |
| Priority 2 SI one-line analyzer spec | [`docs/si-oneline-analyzer-spec.md`](docs/si-oneline-analyzer-spec.md) |

## Design basis

- **IT load:** 100 MW across 120 kW GPU racks with 48 V DC power shelves  
- **Facility:** ~117 MW electrical + ~1.5 MW losses; study PUE ≈ 1.185 including losses  
- **Utility:** dual 230 kV interconnects  
- **Substation:** 2 × 125 MVA, 230/34.5 kV, N+1  
- **MV:** 34.5 kV distributed redundant / block redundant, 4-to-make-3  
- **Standby:** 36 × 3.25 MW Tier-4F generators + 20 MW / 40 MWh BESS for AI load-step smoothing  
- **White space:** 34.5 kV / 415 V, modular UPS 2N / catcher, STS, PDU / RPP / 415 V busway  
- **Cooling:** dedicated 480 V feeds for CDUs, chillers, dry coolers, N+1 pumping  

## Single-line diagram

Open the [SVG](diagrams/single-line-diagram.svg) for the publication view. Mermaid source lives in [`diagrams/single-line-diagram.md`](diagrams/single-line-diagram.md).

```mermaid
flowchart TB
  subgraph UTIL["230 kV Dual Utility Interconnection"]
    UA["Utility Feed A<br/>230 kV · 10,000 MVA"]
    UB["Utility Feed B<br/>230 kV · 9,500 MVA"]
  end

  subgraph SUB["230 / 34.5 kV Substation · N+1"]
    T1["T1 · 125 MVA<br/>230/34.5 kV · Z=10.5%"]
    T2["T2 · 125 MVA<br/>230/34.5 kV · Z=10.5%"]
  end

  subgraph MV["34.5 kV Distributed Redundant Switchgear · 4-to-make-3"]
    MV1["BUS-MV-1 · 40 kA"]
    MV2["BUS-MV-2 · 40 kA"]
    MV3["BUS-MV-3 · 40 kA"]
    MV4["BUS-MV-4 · 40 kA"]
  end

  subgraph STBY["Standby Power"]
    GEN["36 × 3.25 MW Tier-4F<br/>13.8 kV · 117 MW"]
    GSU["GSU equivalent · 40 MVA"]
    BESS["BESS 20 MW / 40 MWh<br/>AI ramp smoothing"]
  end

  subgraph IT["White Space · 100 MW IT"]
    ITX["40 × 3.0 MVA<br/>34.5 kV / 415 V"]
    UPSA["Modular UPS A · 2N"]
    UPSB["Modular UPS B · Catcher"]
    STS["Static Transfer Switch"]
    PDU["PDU / RPP / 415 V busway"]
    RACK["120 kW GPU racks<br/>48 V DC power shelves"]
  end

  subgraph MECH["Liquid Cooling Electrical Feeds"]
    MX["MECH XFMR<br/>34.5 kV / 480 V"]
    CDU["CDU pumps · N+1"]
    CH["Chillers"]
    DC["Dry coolers"]
  end

  UA --> T1 --> MV1
  UB --> T2 --> MV2
  MV1 --- MV2
  MV2 --- MV3
  MV3 --- MV4
  MV4 --- MV1
  GEN --> GSU --> MV3
  BESS --> MV4
  MV1 --> ITX --> UPSA --> STS --> PDU --> RACK
  ITX --> UPSB --> STS
  MV4 --> MX --> CDU
  MX --> CH
  MX --> DC
```

## Studies

```bash
python3 studies/run_study.py
```

The runner reads IEEE/ANSI-style per-unit data from [`studies/model/`](studies/model/) and writes:

- [`studies/reports/load-flow-report.md`](studies/reports/load-flow-report.md) — normal and N-1 voltages, loading, losses, PUE  
- [`studies/reports/short-circuit-report.md`](studies/reports/short-circuit-report.md) — 3φ and SLG duty vs AIC  
- [`studies/reports/breaker-coordination.md`](studies/reports/breaker-coordination.md) — zones, sample settings, NFPA 70E workflow  

Methodology parity with ETAP / SKM is documented in [`studies/methodology.md`](studies/methodology.md).

## C# SCADA / EPMS simulator

```bash
dotnet test Hercx.PowerSim.sln
dotnet run --project src/Hercx.PowerSim.Host -- UtilityFeedALoss
```

The library models breakers, 50/51/87T/27/59 relays, power meters, UPS, generators, and BESS; stubs Modbus TCP and IEC 61850 GOOSE; and includes AI demand forecasting plus predictive maintenance. The host writes `dashboard/telemetry/live.json` for the twin.

## Digital twin dashboard

Open [`dashboard/index.html`](dashboard/index.html) in a browser. Scenario buttons cover:

1. Normal 100 MW  
2. AI Training Spike (+18 MW ramp)  
3. Utility Feed A Loss (N-1 Failover)  
4. Transformer T1 Fault  
5. CDU Pump Trip  

If the C# host has written live telemetry and the page is served over HTTP, the dashboard will ingest that JSON.

## Playbook

The living book is indexed at [`book/README.md`](book/README.md). Chapters 1–12 walk the plant from the 230 kV interconnect to 48 V DC GPU shelves, studies, SCADA/EPMS, and commissioning:

1. [`book/chapters/01-from-code-to-kilovolts.md`](book/chapters/01-from-code-to-kilovolts.md)
2. [`book/chapters/02-utility-interconnection.md`](book/chapters/02-utility-interconnection.md)
3. [`book/chapters/03-the-substation.md`](book/chapters/03-the-substation.md)
4. [`book/chapters/04-mv-distribution-and-redundancy.md`](book/chapters/04-mv-distribution-and-redundancy.md)
5. [`book/chapters/05-generators-and-bess.md`](book/chapters/05-generators-and-bess.md)
6. [`book/chapters/06-ups-sts-and-transformers.md`](book/chapters/06-ups-sts-and-transformers.md)
7. [`book/chapters/07-pdus-rpps-and-busway.md`](book/chapters/07-pdus-rpps-and-busway.md)
8. [`book/chapters/08-48v-dc-gpu-racks.md`](book/chapters/08-48v-dc-gpu-racks.md)
9. [`book/chapters/09-liquid-cooling-electrical-loads.md`](book/chapters/09-liquid-cooling-electrical-loads.md)
10. [`book/chapters/10-load-flow-and-short-circuit-studies.md`](book/chapters/10-load-flow-and-short-circuit-studies.md)
11. [`book/chapters/11-csharp-scada-epms-modbus-iec61850.md`](book/chapters/11-csharp-scada-epms-modbus-iec61850.md)
12. [`book/chapters/12-digital-twins-ai-forecasting-commissioning.md`](book/chapters/12-digital-twins-ai-forecasting-commissioning.md)

Priority 2 tool stack: [`docs/si-oneline-analyzer-spec.md`](docs/si-oneline-analyzer-spec.md).

## About Jeffery Scott Olfert

Jeffery Scott Olfert combines a 1997 B.S. in Electrical & Computer Engineering from Oregon State University and hands-on Oregon State Power Lab experience with 30 years of programming and Principal C#/.NET architecture. He completed the Harvard Business Analytics Program with Distinction in 2021 and is Founder & CTO of Hercx Super Intelligence, LLC, where he builds AI and agent systems. This repository is the intersection of those threads: power-system fundamentals, production software, and Superintelligence applied to the electrical backbone of AI.

## License

Portfolio / reference material. All rights reserved unless a license file is added later.
