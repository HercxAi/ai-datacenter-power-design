# Chapter 5 — Generators and BESS

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## Two clocks: milliseconds and minutes

When utility power disappears, the GPUs do not wait for a diesel to crank. The UPS battery covers milliseconds to minutes. The BESS covers the seconds-to-minutes gap and the AI load steps that generators cannot follow. The generator fleet covers hours.

The physics of power has not changed. A rotating machine still has inertia, a subtransient reactance, and a start time. A battery inverter still has a current limit and a state of charge. Superintelligence helps by forecasting the training ramp, dispatching the BESS before the bus sags, and keeping the start sequence honest in tests.

The standby panel on [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg) shows both machines: **36 × 3.25 MW = 117 MW** on a 13.8 kV paralleling bus, stepped up through a **40 MVA GSU** equivalent onto the 34.5 kV fabric, and a **20 MW / 40 MWh BESS** with **4 × 5 MW PCS at 0.69 kV** behind a **25 MVA collector transformer**.

## The generator fleet

[`../../studies/model/generators.json`](../../studies/model/generators.json) aggregates the fleet as `GEN-FARM`:

| Field | Value |
| --- | --- |
| Unit count | 36 |
| Unit rating | 3.25 MW |
| Fleet MW | 117.0 |
| Fleet MVA | 146.25 at 0.80 PF |
| Voltage | 13.8 kV |
| Xd'' | 0.16 pu |
| X/R | 20.0 |
| Tier | Tier-4F |
| Type | standby diesel/gas |

117 MW of standby against a ~118 MW facility is intentional. The fleet is sized to carry the plant, with the BESS handling the first hit. `BUS-GEN` is the 13.8 kV paralleling bus, **50 kA AIC**, low-resistance grounded. Short-circuit duty there is **38.19 kA** three-phase, **23.6%** margin ([`../../studies/reports/short-circuit-report.md`](../../studies/reports/short-circuit-report.md)).

The GSU equivalent in [`../../studies/model/transformers.json`](../../studies/model/transformers.json) is `GSU-FARM`: 40 MVA, 34.5/13.8 kV, Dyn1, Z = 8.0%, ONAN, landing on `BUS-MV-3`. The 40 MVA rating is an equivalent for the study model, not a claim that one 40 MVA transformer steps up 117 MW. A construction design would show multiple GSUs or a generator bus scheme with several step-up units. The portfolio model collapses that into one equivalent so the fault contribution and the MV landing point stay visible.

## Generator state machine

[`../../src/Hercx.PowerSim/Domain/Generator.cs`](../../src/Hercx.PowerSim/Domain/Generator.cs) is a small, honest state machine:

```
Standby → Cranking (8 s) → Sync (4 s) → Parallel
Parallel / Sync / Cranking → Cooldown → Standby
any start path → Fault
```

That is about **12 seconds** from start command to parallel, which matches the SVG callout of “~10 s start” as a planning figure. Once `Parallel`, `OutputMw` clamps to the dispatch, capped at 3.25 MW.

On `UtilityFeedALoss` with Feed B still healthy, the simulator starts **eight** gensets as spinning reserve and lets Feed B carry the plant. If Feed B were also gone, it would start all 36. After 15 one-second ticks, `FailoverTests.Utility_feed_a_loss_fails_over_ats_then_bess_then_genset_sync` asserts `GeneratorState.Parallel` and `OutputMw > 0`, then asserts the UPS has returned to Online.

The dashboard Utility Feed A Loss scenario shows **8.4 MW** of generator output and the card “8 units cranking/sync.” That is the twin’s picture of the same reserve.

## Why AI training needs a BESS

A GPU training cluster does not ramp like an office building. A job starts, thousands of accelerators step from idle to full power, and the hall demand can move tens of megawatts in seconds. Transformers and LTCs follow slowly. Generators follow more slowly. The utility interconnect may have a ramp-rate clause.

The BESS is the shock absorber. [`../../src/Hercx.PowerSim/Domain/BessSystem.cs`](../../src/Hercx.PowerSim/Domain/BessSystem.cs) models **20 MW / 40 MWh** with modes `Idle`, `PeakShaving`, `RampSmoothing`, `Charging`, and `Fault`. Dispatch is clamped to ±20 MW. State of charge starts at **85%**. Energy accounting is watt-hours: `deltaMwh = DispatchMw * seconds / 3600`. At 5% SoC the system drops to Idle rather than pretending it can still push 20 MW.

Study-model parameters:

| Object | Value |
| --- | --- |
| `BESS-PCS` | 20 MW / 40 MWh, 22 MVA, 0.690 kV, Xd'' 0.25 pu |
| `BESS-XFMR` | 25 MVA, 34.5/0.690 kV, Dyn11, Z = 6.5%, KNAN |
| `BUS-BESS` | 34.5 kV collector, 40 kA AIC |
| Duty | AI training load-step smoothing |
| Fault duty at `BUS-BESS` | 5.36 kA 3φ, 86.6% AIC margin |

The BESS collector is a weak fault source compared with the utility. Inverter current limits are doing that. Protection on this bus is a different conversation from protection on `BUS-MV-1`.

## How the simulator dispatches storage

| Scenario | BESS mode | Dispatch |
| --- | --- | --- |
| Normal | Idle | 0 MW |
| AI Training Spike | RampSmoothing | forecaster target, clamped to 20 MW |
| Utility Feed A Loss | RampSmoothing | 18.0 MW |
| Transformer T1 Fault | PeakShaving | 8.0 MW |
| CDU Pump Trip | Idle | 0 MW |

`AiTrainingSpike` raises IT load from 100 MW to **118 MW** and mechanical load by **2.4 MW**, appends the ramp samples `[102, 106, 111, 118]` to the history, asks [`../../src/Hercx.PowerSim/Ai/DemandForecaster.cs`](../../src/Hercx.PowerSim/Ai/DemandForecaster.cs) for a five-minute forecast, and dispatches the recommended BESS target. The test `Ai_training_spike_dispatches_bess_ramp_smoothing` asserts IT at 118 MW, mode RampSmoothing, and dispatch between 0.1 and 20 MW.

The dashboard spike scenario shows **12.4 MW** of BESS discharge, T1/T2 at 71%, and UPS load at 91%. Meter THD on `BUS-MV-1` rises from 4.2% to **6.8%** in the simulator because GPU rectifier content rises with the training load.

## Ride-through order

Chapter 1 named the failover order. Here it is with the timers the code actually uses:

1. Utility Feed A opens (`52-U-A`).
2. ATS aligns to Feed B.
3. UPS-A and UPS-B transfer to battery (8 minutes at full load in `UpsSystem`).
4. BESS discharges 18 MW in RampSmoothing.
5. Eight gensets crank (8 s) and sync (4 s).
6. After 3 seconds on Feed B, or once the started gensets are Parallel, the UPS units return to Online.

The 3-second Feed B restore is a simulator simplification so a unit test can finish. A real ATS and UPS return-to-normal sequence is slower and is governed by the UPS vendor and the commissioning script. The order is the part that must stay true: battery first, BESS bridging, gensets last.

## Fuel, emissions, and the Tier-4F label

Tier-4F is an EPA emissions tier for stationary engines. It does not mean the generators are uninterruptible. It means the exhaust aftertreatment meets a regulatory bar. Runtime still depends on fuel storage, which this portfolio does not size. A real basis of design would state hours of on-site fuel at full facility load, refill contracts, and whether the machines are diesel, natural gas, or dual fuel. The model’s type string is `standby-diesel-gas` to keep that choice open.

## Superintelligence on the standby layer

The useful SI loop at this layer is forecast → dispatch → verify:

1. Sample IT demand (the simulator keeps a short history).
2. Fit a slope (`DemandForecaster.EstimateSlope` is ordinary least squares).
3. If the projected ramp exceeds 8 MW, dispatch BESS up to 20 MW.
4. Watch MV voltage. The simulator drops `BUS-MV-1` to 0.978 pu on the spike.
5. After the event, compare forecast to actual and keep the residual.

That is iterative engineering. The first threshold will be wrong. The tests lock the behavior that must not regress: a flat load leaves the BESS in reserve; a 100 → 118 MW ramp sets a positive dispatch target.

The analyzer spec in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md) adds the planning version of the same idea: a training-cluster ramp case and an N-1 stress test for 100+ kW liquid-cooled racks, because the steady-state 100 MW load flow does not exercise the BESS at all.

## What to run

```bash
dotnet test Hercx.PowerSim.sln --filter "Failover|Demand_forecaster"
dotnet run --project src/Hercx.PowerSim.Host -- AiTrainingSpike
dotnet run --project src/Hercx.PowerSim.Host -- UtilityFeedALoss
```

Open the dashboard and click **AI Training Spike (+18 MW ramp)**, then **Utility Feed A Loss**. Watch BESS MW, generator MW, and UPS state.

## Honest engineering note

Generator start times, BESS dispatch, and the 40 MVA GSU equivalent are simulation and planning values. They are not a generator factory test, a BESS UL 9540 package, a fuel study, or a PE-stamped standby-power design. Paralleling controls, reverse-power protection, and islanding detection still belong on issued-for-construction drawings.

The next chapter steps down from 34.5 kV to 415/480 V and covers the UPS, STS, and unit-substation transformers that form the white-space contract.
