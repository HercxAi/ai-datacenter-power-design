# Super Intelligence Power

**Subtitle:** A Playbook for Designing AI Data Centers with Superintelligence

**Author:** Jeffery Scott Olfert  
**Audience:** Software engineers, SREs, and platform architects moving into AI data center power roles  
**Companion repository:** [ai-datacenter-power-design](../README.md)  
**Book index:** [book/README.md](README.md)  
**Priority 2 tool stack:** [SI One-Line Analyzer spec](../docs/si-oneline-analyzer-spec.md)

## Positioning

This playbook is written for people who already think in systems, state machines, and production incidents, and who now have to reason about 230 kV interconnects, 34.5 kV redundancy, UPS ride-through, and 48 V GPU shelves.

The physics of power has not changed. Ohm’s law, transformer impedance, fault duty, and heat rejection still govern the plant. The breakthrough is applying Superintelligence to make the electrical design better, combined with 20 years of iterative agile engineering that traditional power engineering workflows lack.

Traditional studies still matter. ETAP and SKM remain the language of utilities and authorities having jurisdiction. What changes is the loop around those studies: runnable models, digital twins, AI demand forecasts, and commissioning evidence that a software engineer can execute, diff, and improve.

## Target reader

- Principal / staff software engineers who will own EPMS, SCADA, or capacity automation
- Data-center infrastructure engineers who want a software-native view of the one-line
- Technical founders specifying an AI training hall without a 200-page basis-of-design yet

The reader is assumed to know git, tests, and distributed systems. The reader is **not** assumed to hold a PE license. Every chapter points back to a runnable artifact in this repository.

## Chapter outline

1. **From Code to Kilovolts** — How software and systems intuition maps onto buses, breakers, and protection. [`chapters/01-from-code-to-kilovolts.md`](chapters/01-from-code-to-kilovolts.md).
2. **Utility Interconnection** — Dual 230 kV feeds, fault MVA, utility protection, and why the campus starts outside the fence. [`chapters/02-utility-interconnection.md`](chapters/02-utility-interconnection.md).
3. **The Substation** — 2 × 125 MVA, 230/34.5 kV N+1 transformers, LTC, and differential protection. [`chapters/03-the-substation.md`](chapters/03-the-substation.md).
4. **MV Distribution and Redundancy** — Distributed redundant / block redundant 4-to-make-3 switchgear and what “concurrently maintainable” actually means. [`chapters/04-mv-distribution-and-redundancy.md`](chapters/04-mv-distribution-and-redundancy.md).
5. **Generators and BESS** — 36 × 3.25 MW Tier-4F standby plus 20 MW / 40 MWh storage for AI training load-step smoothing. [`chapters/05-generators-and-bess.md`](chapters/05-generators-and-bess.md).
6. **UPS, STS, and Transformers** — 34.5 kV to 415/480 V, modular 2N / catcher UPS, and static transfer. [`chapters/06-ups-sts-and-transformers.md`](chapters/06-ups-sts-and-transformers.md).
7. **PDUs, RPPs, and Busway** — Getting 415 V to the row without turning the white space into a cable tray museum. [`chapters/07-pdus-rpps-and-busway.md`](chapters/07-pdus-rpps-and-busway.md).
8. **48 V DC GPU Racks** — 120 kW racks, power shelves, and why the last meter of the plant is a computer power supply. [`chapters/08-48v-dc-gpu-racks.md`](chapters/08-48v-dc-gpu-racks.md).
9. **Liquid-Cooling Electrical Loads** — CDUs, chillers, dry coolers, N+1 pumping, and why PUE is an electrical problem. [`chapters/09-liquid-cooling-electrical-loads.md`](chapters/09-liquid-cooling-electrical-loads.md).
10. **Load Flow and Short-Circuit Studies** — ETAP / SKM parity using [`../studies/`](../studies/) and IEEE 141 / ANSI C37.010 / NFPA 70E workflow. [`chapters/10-load-flow-and-short-circuit-studies.md`](chapters/10-load-flow-and-short-circuit-studies.md).
11. **C# SCADA / EPMS with Modbus TCP and IEC 61850** — Breakers, relays, meters, and protocol stubs in [`../src/Hercx.PowerSim/`](../src/Hercx.PowerSim/). [`chapters/11-csharp-scada-epms-modbus-iec61850.md`](chapters/11-csharp-scada-epms-modbus-iec61850.md).
12. **Digital Twins, AI Forecasting, and L1–L5 Commissioning** — The dashboard, demand forecast, predictive maintenance, and the path from factory test to integrated systems test. [`chapters/12-digital-twins-ai-forecasting-commissioning.md`](chapters/12-digital-twins-ai-forecasting-commissioning.md).

Priority 2 tool-stack architecture: [`../docs/si-oneline-analyzer-spec.md`](../docs/si-oneline-analyzer-spec.md) — Module 1 one-line ingestion and SI analysis engine.

## Living GitHub book vs. standalone published artifact

| Track | What it is | Strength | Limit |
| --- | --- | --- | --- |
| Living GitHub-hosted book | Markdown chapters linked to this repo’s C# simulator, SVG one-line, study runner, and dashboard | Always matches the code; readers can run `dotnet test` and `python3 studies/run_study.py` | Less convenient for linear reading on a plane or in print |
| Standalone published artifact | Pandoc / mdBook export to PDF, EPUB, Leanpub, or KDP | Durable, citeable, bookstore-shaped | Drifts from the simulator unless export is automated |

**Recommendation: dual-track.** Keep the canonical text in this repository so every claim can point at a diagram, a JSON impedance, a test, or a dashboard scenario. Export the same Markdown through Pandoc or mdBook for PDF/EPUB/Leanpub/KDP when a chapter set is stable. Superintelligence helps write and check the book; the git history keeps it honest.

## How to read with the repo

1. Open [`../diagrams/single-line-diagram.svg`](../diagrams/single-line-diagram.svg).
2. Run [`../studies/run_study.py`](../studies/run_study.py) and read the reports.
3. Run `dotnet test` against [`../Hercx.PowerSim.sln`](../Hercx.PowerSim.sln).
4. Open [`../dashboard/index.html`](../dashboard/index.html) and exercise the five scenarios.

## Disclaimer

This playbook and repository are a reference / portfolio design and simulation. They are not a PE-stamped construction drawing set, arc-flash label package, or utility interconnection agreement.
