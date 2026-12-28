# Chapter 2 — Utility Interconnection

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## The campus starts outside the fence

Chapter 1 walked the chain from 230 kV to 48 V DC. This chapter stays at the first hop. Every megawatt the GPUs will ever draw has to enter the site through a utility interconnect, and every fault the plant will ever see is limited first by what the grid is willing to deliver.

The physics of power has not changed. Available fault MVA still sets the Thevenin impedance at the point of interconnection. Cable resistance and reactance still drop voltage. A 40 kA breaker still has to interrupt whatever the source can push. Superintelligence does not rewrite those constraints. It lets a designer pull the utility data, the one-line, and the study model into one loop, then iterate until the interconnect, the AIC ratings, and the N-1 story all agree.

Open [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg). The top panel is the dual utility interconnection: Feed A at 10,000 MVA fault duty, Feed B at 9,500 MVA, both at 230 kV, each behind a 40 kA breaker (`52-U-A` and `52-U-B`). That is the contract this campus is designed around.

## What the utility actually sells you

A 100 MW AI hall is a large industrial load with a nasty dynamic signature. Training clusters ramp in seconds. Rectifiers draw harmonic current. The utility cares about four numbers before it cares about your PUE:

1. **Contract demand and ramp rate.** Can the local transmission system absorb a +18 MW training spike without voltage sag on neighboring feeders?
2. **Available fault MVA and X/R.** These two numbers become the source impedance in every short-circuit study downstream.
3. **Voltage schedule.** The model in [`../../studies/model/buses.json`](../../studies/model/buses.json) holds Feed A at 1.020 pu and Feed B at 1.018 pu, with Feed B at −1.2°. That is a planning schedule, not a live SCADA snapshot.
4. **Protection interface.** Line differential (87L) or distance (21) on the utility side has to coordinate with the campus 52-U breakers and the transformer 87T zones in Chapter 3.

In software terms, the utility interconnect is the ingress SLA. You do not get to invent the source impedance. You measure it, you model it, and you design every downstream rating against it.

## Dual 230 kV feeds as multi-region ingress

This design uses two independent 230 kV interconnects rather than a single tap with a spare breaker. Independence is the point. Two breakers on the same bus are not two sources.

| Bus | Nominal | Slack V | Fault MVA | X/R | AIC | Grounding |
| --- | --- | --- | --- | --- | --- | --- |
| `BUS-UTIL-A` | 230 kV | 1.020 pu | 10,000 | 15.0 | 40 kA | solid |
| `BUS-UTIL-B` | 230 kV | 1.018 pu | 9,500 | 14.5 | 40 kA | solid |

Those values live in [`../../studies/model/buses.json`](../../studies/model/buses.json). The equivalent sources in [`../../studies/model/generators.json`](../../studies/model/generators.json) are `UTIL-A` and `UTIL-B`, each modeled at 150 MVA with `xdppPu` 0.12.

From the interconnect to the transformer high-side, the plant uses 230 kV XLPE single-core trefoil:

| Cable | Length | R | X | Ampacity |
| --- | --- | --- | --- | --- |
| `UG-UTIL-A` | 0.45 km | 0.036 Ω/km | 0.145 Ω/km | 1,200 A |
| `UG-UTIL-B` | 0.52 km | 0.036 Ω/km | 0.145 Ω/km | 1,200 A |

See [`../../studies/model/cables.json`](../../studies/model/cables.json). At normal split loading the study reports both underground runs at **12.7%** ampacity. On the `n1-utility-a` case, Feed A drops to 0% and `UG-UTIL-B` rises to **25.5%**. The copper is sized for the N-1 current, with margin left for a future hall.

## Fault current the grid is willing to deliver

The short-circuit runner in [`../../studies/run_study.py`](../../studies/run_study.py) converts utility fault MVA to a per-unit Thevenin impedance on the 100 MVA system base:

```
Z_util ≈ R + j (S_base / S_fault)
```

With 10,000 MVA on a 100 MVA base, the reactive part is 0.01 pu before cable impedance is added. The published results in [`../../studies/reports/short-circuit-report.md`](../../studies/reports/short-circuit-report.md) are:

| Bus | 3φ kA | SLG kA | Peak kA | AIC | Margin |
| --- | --- | --- | --- | --- | --- |
| `BUS-UTIL-A` | 25.05 | 25.91 | 64.55 | 40 kA | 37.4% |
| `BUS-UTIL-B` | 25.05 | 25.91 | 64.55 | 40 kA | 37.4% |
| `BUS-T1-HV` | 24.74 | 25.59 | 63.57 | 40 kA | 38.2% |
| `BUS-T2-HV` | 24.74 | 25.59 | 63.57 | 40 kA | 38.2% |

A 40 kA, 230 kV breaker with 25 kA of available duty is a planning pass, not a blank check. Peak current of 64.55 kA is the close-and-latch conversation. The methodology note in [`../../studies/methodology.md`](../../studies/methodology.md) records that this runner uses the IEC 60909 κ peak factor as a conservative screen; a commercial ANSI C37.010 study still belongs in ETAP or SKM before construction.

## N-1 at the interconnect

The load-flow case `n1-utility-a` in [`../../studies/reports/load-flow-report.md`](../../studies/reports/load-flow-report.md) opens Feed A and puts the plant on T2 / Feed B:

- `BUS-UTIL-A` and `BUS-T1-HV` go to 0.000 pu.
- `BUS-UTIL-B` loading rises to **97.4%** of the 125 MVA transformer path.
- T2 carries **121.74 MVA** at **97.4%**.
- Facility load including losses is **118.66 MW**, PUE **1.187**.
- `BUS-PDU` sags to **0.9763 pu**, still inside the 0.95–1.05 pu ANSI C84.1 Range A planning band.

The C# simulator encodes the operational sequence, not just the steady-state voltages. In [`../../src/Hercx.PowerSim/Simulation/PowerPlantSimulator.cs`](../../src/Hercx.PowerSim/Simulation/PowerPlantSimulator.cs), `PlantScenario.UtilityFeedALoss` opens `52-U-A`, transfers the ATS, puts both UPS systems on battery, dispatches the BESS at 18 MW of ramp smoothing, and starts eight gensets as spinning reserve while Feed B carries the plant. The xUnit test `Utility_feed_a_loss_fails_over_ats_then_bess_then_genset_sync` in [`../../tests/Hercx.PowerSim.Tests/FailoverTests.cs`](../../tests/Hercx.PowerSim.Tests/FailoverTests.cs) is the regression lock on that sequence.

Run it:

```bash
python3 studies/run_study.py
dotnet test Hercx.PowerSim.sln
dotnet run --project src/Hercx.PowerSim.Host -- UtilityFeedALoss
```

Then open [`../../dashboard/index.html`](../../dashboard/index.html) and click **Utility Feed A Loss (N-1 Failover)**. Watch Utility A go to 0 MW and Utility B pick up the hall.

## What Superintelligence changes at the interconnect

A legacy interconnect package is a PDF one-line, a utility fault study from three years ago, and a spreadsheet of AIC ratings. The loop is slow because the artifacts do not execute.

The SI-native loop this playbook is building toward looks like this:

1. Ingest the utility one-line and the campus one-line (PDF, SVG, or JSON netlist).
2. Bind every bus to the canonical names already used here: `BUS-UTIL-A`, `BUS-T1-HV`, `BUS-MV-1`.
3. Re-run IEEE 141 load flow and ANSI / IEC fault duty whenever the utility revises fault MVA.
4. Emit a short discrepancy brief: which breaker is now inside 10% of AIC, which N-1 case now overloads T2, which voltage left the planning band.

That Module 1 engine is specified in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md). The JSON model in `studies/model/` is the canonical schema that engine has to round-trip.

Agile iteration matters here because utility data changes. A neighboring solar plant comes online and fault MVA moves. A line is reconductored and X/R moves. If the campus model cannot be re-solved the same afternoon, the AIC conversation is already stale.

## Protection at the fence line

[`../../studies/reports/breaker-coordination.md`](../../studies/reports/breaker-coordination.md) assigns the 230 kV utility zone to `52-U-A` / `52-U-B` with 87L / 21 primary protection and utility remote 21/67 backup. The campus does not own the utility relays. The campus does own the trip matrix that opens the local 52 when the line relay asserts, and the EPMS that has to show that trip in under a second.

In the simulator, `Breaker` (`52-U-A`, ANSI `52-HV`, 230 kV, 40 kA) is a real state machine: Open, Closed, Tripped, RackedOut, Lockout. A tripped or locked-out breaker refuses `Close()` until `Reset()`. That is the same interlock a commissioning agent checks with a meter and a radio.

## What to take into Chapter 3

The interconnect delivers two things to the substation: a voltage schedule near 1.02 pu, and a fault duty near 25 kA at 230 kV. T1 and T2 have to transform that power to 34.5 kV, limit the fault current that reaches the MV switchgear, and survive the loss of either unit.

## Honest engineering note

This chapter uses the repository’s reference interconnect: dual 230 kV sources, published fault MVA, and a transparent study runner. It is not a utility interconnection agreement, a facilities study, or a PE-stamped protection package. Issued-for-construction work still belongs with the serving utility and a licensed engineer of record.

The next chapter is the substation: 2 × 125 MVA, 230/34.5 kV, N+1, LTC, and differential protection.
