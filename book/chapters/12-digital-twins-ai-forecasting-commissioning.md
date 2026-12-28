# Chapter 12 — Digital Twins, AI Forecasting, and L1–L5 Commissioning

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## The plant is not done when the one-line is drawn

A digital twin is a running model that stays coupled to the plant. Commissioning is the evidence that the real plant matches the design. Forecasting is how the twin earns its keep before the next training job starts.

The physics of power has not changed. A twin that ignores transformer impedance or BESS energy limits is a cartoon with better graphics. Superintelligence helps by forecasting demand, flagging asset wear, and comparing live telemetry to the study. Iterative agile engineering helps by treating every commissioning level as a test suite that can fail.

Open [`../../dashboard/index.html`](../../dashboard/index.html). The header reads **100 MW AI Data Center Power Chain** and **230 kV → 34.5 kV → 415 V → 48 V DC + liquid cooling**. Five scenario buttons match the simulator.

## The twin you can click

| Button | What it exercises |
| --- | --- |
| Normal 100 MW | Dual utility, T1/T2 ~49%, BESS idle, PUE 1.170 on the dashboard boundary |
| AI Training Spike (+18 MW ramp) | IT 118 MW, BESS 12.4 MW, T1 hot-spot watch, UPS high load |
| Utility Feed A Loss (N-1 Failover) | Feed A lost, ATS to Feed B, BESS 18 MW, eight gensets |
| Transformer T1 Fault | 87T, 86 lockout, GOOSE, T2 at 97% |
| CDU Pump Trip | P2 carrying the loop, IT still 2N, watch inlet temps |

The dashboard can run from built-in scenario data in [`../../dashboard/js/dashboard.js`](../../dashboard/js/dashboard.js) or, with `?live=1` over HTTP, from `dashboard/telemetry/live.json` written by the C# host. Sample telemetry is in [`../../dashboard/telemetry/sample.json`](../../dashboard/telemetry/sample.json).

Bus table ids match the study: `BUS-UTIL-A`, `BUS-MV-1`, `BUS-LV-IT`, `BUS-PDU`, `BUS-48VDC`, `BUS-LV-MECH`. If a twin invents its own names, it cannot be joined to the one-line.

## Demand forecasting

[`../../src/Hercx.PowerSim/Ai/DemandForecaster.cs`](../../src/Hercx.PowerSim/Ai/DemandForecaster.cs) fits a least-squares slope to recent IT MW samples (treated as 1-minute samples), projects a 5-minute horizon, and declares a training spike when the ramp is at least **8 MW**. On a spike it recommends a BESS dispatch target clamped to **20 MW**.

The narrative strings are operator-facing:

- Spike: `AI training ramp of {ramp} MW projected; dispatch {bess} MW BESS to hold the 34.5 kV bus.`
- Flat: `IT demand stable near {current} MW; BESS remains in reserve.`

Tests: a 100 → 118 MW history must detect a spike and set a dispatch between 1 and 20 MW; a flat 100 MW history must leave BESS at 0.

This is a transparent baseline, not a neural net. A later SI model can replace the slope fit. It still has to beat this baseline on the same histories, and it still has to emit a BESS target the `BessSystem` can clamp.

## Predictive maintenance

[`../../src/Hercx.PowerSim/Ai/PredictiveMaintenanceEngine.cs`](../../src/Hercx.PowerSim/Ai/PredictiveMaintenanceEngine.cs) is rule-based on purpose. Rules an operator can read are rules an operator will trust.

Transformer:

- Hot-spot ≥ 110 °C warning, ≥ 120 °C critical
- Hydrogen ≥ 100 ppm warning
- Acetylene ≥ 1.0 ppm critical (IEEE C57.104 watch)

UPS:

- Capacitor health ≤ 85% warning, ≤ 70% critical
- Load ≥ 90% warning

The T1 fault scenario feeds 128 °C, 180 ppm hydrogen, and 3.4 ppm acetylene, and the telemetry alerts contain hot-spot or acetylene text. The normal dashboard already warns that UPS-B capacitors are at 82%.

## L1–L5 commissioning

Data-center commissioning is usually staged. The names vary by firm; the evidence does not.

| Level | Name | Evidence on this plant |
| --- | --- | --- |
| L1 | Factory acceptance | Transformer FAT, UPS FAT, generator load bank, BESS PCS factory test. Nameplate Z%, losses, and AIC match the purchase order. |
| L2 | Site acceptance / component | Receipt inspection, insulation resistance, turns ratio, relay injection of 87T / 50/51 / 27/59. `ProtectiveRelay.Evaluate` is the software twin of that injection. |
| L3 | System startup | Energize 230 kV, close T1/T2, prove MV voltages near the study’s 1.03 pu, prove UPS Online. Compare live meters to `run_study.py` normal case. |
| L4 | Functional performance | Pull Feed A. Confirm ATS, UPS battery, BESS bridge, genset start. Trip T1 on a test differential. Trip CDU-P1. Each L4 script is a dashboard scenario. |
| L5 | Integrated systems test | Run a training-like IT ramp with cooling, EPMS, BMS, and failover together. Watch PUE, inlet temps, MV voltage, and BESS SoC on one timeline. |

The repository already encodes L4 as scenarios and tests. L5 is the training spike plus cooling ramp plus EPMS alerts, which the spike scenario begins to show (IT 118 MW, mechanical 16.9 MW, BESS smoothing, T1 thermal watch).

A commissioning agent’s question is always: **show me**. The twin’s answer is a scenario, a telemetry file, and a test that failed or passed.

## Closing the loop with the study

After L3, bus voltages should land near the study:

- `BUS-MV-1` near 1.03 pu normal
- `BUS-PDU` near 0.993 pu normal
- `BUS-48VDC` near 0.992 pu

After L4 Feed A loss, T2 loading should land near 97%, not 110%. After L4 T1 fault, `52-T1-S` should be lockout and T2 should carry the plant.

If live numbers disagree with [`../../studies/reports/load-flow-report.md`](../../studies/reports/load-flow-report.md), the discrepancy is the work. Either the model is wrong, the plant is wrong, or the meters are scaled wrong. Superintelligence is useful here because it can compare hundreds of points. The human still decides which of the three is true.

## The Priority 2 tool stack

This playbook’s companion specification, [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md), defines **Module 1: One-Line Ingestion & SI Analysis Engine**. That is the tool I want in my hands when I walk into a client as an outside principal: ingest their actual one-line, bind it to the canonical bus-branch schema, run IEEE 141 load flow, ANSI C37.010 fault/AIC, and IEEE 1584 / NFPA 70E validation, stress-test AI training ramps and N-1 for 100+ kW liquid-cooled racks, and hand back a **five-minute executive discrepancy brief**.

The living GitHub book stays honest because every chapter points at a runnable artifact. The analyzer is how that habit leaves this repository and walks onto a client site.

## Dual-track publication

[`../OUTLINE.md`](../OUTLINE.md) recommends a dual track: keep the canonical text in this repository, and export through Pandoc or mdBook when a chapter set is stable. Superintelligence helps write and check the book. Git history keeps it honest. A chapter that cites 97.4% T2 loading has to match `load-flow-report.md` after every study change.

## What to run before you call the plant commissioned

```bash
python3 studies/run_study.py
dotnet test Hercx.PowerSim.sln
dotnet run --project src/Hercx.PowerSim.Host -- AiTrainingSpike
```

Then open the dashboard and click all five scenarios. If any scenario disagrees with the chapter that described it, stop and reconcile. That reconciliation is the job.

## Honest engineering note

The dashboard, forecaster, and maintenance engine are reference simulations. They are not a certified EMS, not a utility SCADA, and not a commissioning authority’s signed L5 report. L1–L5 on a real campus still requires vendor FATs, calibrated instruments, NFPA 70E labeling, and a licensed engineer of record.

## End of the playbook, start of the practice

Chapter 1 said the plant is a distributed system that happens to obey Maxwell. Chapters 2 through 12 walked that system from the utility fence to the GPU shelf, through the studies, the EPMS, and the twin. The physics did not change along the way. What changed is the loop: runnable models, tests, telemetry, and Superintelligence applied to make the electrical design better, faster, and more honest than a static PDF workflow.

Keep the one-line executable. Keep the N-1 cases in CI. Keep the discrepancy brief short enough to read in five minutes. That is the practice.
