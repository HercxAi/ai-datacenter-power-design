# Chapter 3 — The Substation

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## Two transformers, one plant

The substation is where 230 kV becomes 34.5 kV and where N+1 stops being a slogan. This design uses **T1** and **T2**, each **125 MVA**, **230/34.5 kV**, **Z = 10.5%**, vector group **YNd1**, with on-load tap changers parked at **+2.5%** (`tapPu` 1.025). Either unit is intended to carry the facility if the other is out.

The physics of power has not changed. Percent impedance still limits fault current and still causes voltage drop under load. Copper loss still scales with the square of current. An LTC still moves the secondary voltage in discrete steps. Superintelligence helps by keeping the nameplate, the study model, the one-line, and the relay settings in one executable graph so an N+1 claim can be re-proved after every rating change.

Look at the substation panel on [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg): T1 feeds `BUS-MV-1` through `52-T1-S`; T2 feeds `BUS-MV-2` through `52-T2-S`. The 87T callout is on the drawing because differential protection is the reason a transformer fault does not become a bus fault.

## Nameplate data the study actually uses

[`../../studies/model/transformers.json`](../../studies/model/transformers.json) is the source of truth for this chapter:

| Field | T1 / T2 |
| --- | --- |
| Rated MVA | 125.0 |
| HV / LV | 230 kV / 34.5 kV |
| Vector group | YNd1 |
| Z% | 10.5 |
| X/R | 45.0 |
| No-load loss | 62 kW |
| Load loss | 310 kW |
| Tap | 1.025 pu |
| Cooling | ONAN/ONAF/OFAF |
| Redundancy | N+1 with the other unit |

YNd1 means the 230 kV winding is grounded-wye and the 34.5 kV winding is delta, with a 30° displacement. That choice sets zero-sequence paths: ground faults on the MV side do not freely circulate into the HV system the way a grounded-wye/grounded-wye bank would. The MV buses in [`../../studies/model/buses.json`](../../studies/model/buses.json) are **low-resistance grounded**, which is the usual data-center compromise between arc energy and the ability to detect a ground fault.

Cooling class ONAN/ONAF/OFAF is how a 125 MVA transformer earns its keep. Oil natural / air natural is the base rating. Fans and pumps raise the allowable MVA. The study uses the 125 MVA nameplate as the planning rating. A real procurement package would list the three-stage ratings separately and would put winding temperature on the EPMS.

## Normal split and the N+1 proof

The normal load-flow case in [`../../studies/reports/load-flow-report.md`](../../studies/reports/load-flow-report.md) splits the plant evenly:

| Transformer | Rated | Through | Loading | Loss |
| --- | --- | --- | --- | --- |
| T1 | 125.0 MVA | 60.87 MVA | 48.7% | 0.136 MW |
| T2 | 125.0 MVA | 60.87 MVA | 48.7% | 0.136 MW |

Facility load including 1.510 MW of losses is **118.51 MW**. Each transformer is loafing at half load, which is exactly where you want an N+1 pair on a normal Tuesday.

The `n1-t1` case is the proof:

| Transformer | Through | Loading | Loss |
| --- | --- | --- | --- |
| T1 | 0.00 MVA | 0.0% | 0.062 MW (no-load still counted on the remaining model path as documented) |
| T2 | 121.74 MVA | **97.4%** | 0.356 MW |

T2 at 97.4% is inside the 100% planning gate. [`../../studies/run_study.py`](../../studies/run_study.py) exits non-zero if T2 exceeds 100% on this case. That is a software assertion wrapped around an electrical claim.

Voltages on `n1-t1`:

- `BUS-MV-1` through `BUS-MV-4` sit between **1.0115 and 1.0135 pu**.
- `BUS-LV-IT` is **0.9957 pu**.
- `BUS-PDU` is **0.9763 pu**.
- `BUS-48VDC` is **0.9920 pu**.

The LTC boost of +2.5% is doing real work. Without it, the 10.5% impedance drop on a fully loaded 125 MVA transformer would push the MV bus closer to the bottom of the ANSI C84.1 band once the IT and mechanical transformers take their share.

## Why 10.5% impedance is a design choice

Transformer impedance is a trade. Higher Z% lowers fault current on the 34.5 kV bus and raises voltage drop. Lower Z% does the opposite.

On this plant the 34.5 kV buses see **32.10 kA** three-phase duty against **40 kA** AIC, a **19.8%** margin ([`../../studies/reports/short-circuit-report.md`](../../studies/reports/short-circuit-report.md)). That 32 kA number is the parallel contribution of T1 and T2 plus the utility source, reduced through 10.5% impedance. If someone later swaps in 8% transformers to chase voltage regulation, the MV AIC conversation reopens immediately.

X/R of 45 is high, which is normal for a large power transformer. High X/R means a slower DC decrement and a higher asymmetrical peak. The study reports MV peak current of **86.80 kA**. Close-and-latch ratings have to cover that peak even when the symmetrical interrupting rating looks comfortable.

## Differential protection and 86 lockout

[`../../studies/reports/breaker-coordination.md`](../../studies/reports/breaker-coordination.md) sets the planning 87T values:

- Pickup **0.30 pu**
- Slope **25/40%**
- Unrestrained **8 pu**
- Fault duty at `BUS-MV-1`: **32.10 kA**

Differential protection compares current into the transformer with current out. Through-faults cancel. Internal faults do not. When 87T asserts, both sides of the transformer trip and an **86** lockout relay blocks reclose until a human resets it. That is the electrical form of “do not retry a corrupted write.”

The C# model implements this path in [`../../src/Hercx.PowerSim/Simulation/PowerPlantSimulator.cs`](../../src/Hercx.PowerSim/Simulation/PowerPlantSimulator.cs). `ProtectiveRelay` `87T-T1` uses `differentialPickupPu: 0.30`. On `PlantScenario.TransformerT1Fault` the simulator evaluates a differential of **0.62 pu**, trips `52-T1-P` and `52-T1-S`, locks both out with `86-T1`, and publishes an IEC 61850 GOOSE trip for `52-T1-S`. T2 stays closed. The BESS peak-shaves 8 MW while T2 takes the plant.

The test `Transformer_87t_trip_locks_out_t1_and_publishes_goose` in [`../../tests/Hercx.PowerSim.Tests/RelayAndBreakerTests.cs`](../../tests/Hercx.PowerSim.Tests/RelayAndBreakerTests.cs) asserts lockout on both T1 breakers, T2 still closed, and a round-trip GOOSE encode/decode.

`Breaker.Close()` returns false while the state is `Lockout` or `Tripped`. `Reset()` is required first. That is the same rule as the 86 handle on the relay panel.

## Thermal and DGA: the transformer as a monitored asset

A 125 MVA transformer fails in ways a software engineer can instrument. The digital twin watches hot-spot temperature and dissolved-gas signatures through [`../../src/Hercx.PowerSim/Ai/PredictiveMaintenanceEngine.cs`](../../src/Hercx.PowerSim/Ai/PredictiveMaintenanceEngine.cs):

| Signal | Watch | Emergency |
| --- | --- | --- |
| Hot-spot | ≥ 110 °C warning | ≥ 120 °C critical |
| Hydrogen | ≥ 100 ppm warning | — |
| Acetylene | — | ≥ 1.0 ppm critical (possible arcing, IEEE C57.104 watch) |

On the T1 fault scenario the simulator feeds T1 a hot-spot of **128.0 °C**, hydrogen **180 ppm**, and acetylene **3.4 ppm**. On the AI training spike, T1 hot-spot is **112.4 °C** at 71% load, which trips the 110 °C watch. Those thresholds are simplified for the twin; they are still the right shape of conversation for an EPMS.

Open [`../../dashboard/index.html`](../../dashboard/index.html) and click **Transformer T1 Fault**. The status card reads “T1 86 lockout · T2 97%,” matching the study’s 97.4% N-1 loading.

## Agile iteration on the substation

The first one-line I would draw in a design review has two transformers and a hope. The second iteration adds Z%, X/R, losses, tap, vector group, and AIC. The third adds the N-1 load flow. The fourth adds 87T pickup and the 86 lockout matrix. The fifth adds DGA and hot-spot to the EPMS.

That loop is ordinary agile engineering applied to a substation. Superintelligence compresses the search: alternate Z% values, alternate tap schedules, alternate N-1 sharing, and flag the combinations that push MV duty through 40 kA or T2 through 100%. The human still signs the protection settings. The model still has to match the nameplate.

The Priority 2 analyzer in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md) treats T1 and T2 as first-class branch objects with `ratedMva`, `zPct`, `xr`, `tapPu`, and `vectorGroup`. If a client one-line shows 100 MVA transformers on a 118 MW facility, the discrepancy brief has to say so in the first five minutes.

## What to run

```bash
python3 studies/run_study.py
# confirm n1-t1: T2 loading 97.4%, all buses PASS
dotnet test Hercx.PowerSim.sln --filter Transformer_87t
```

Read the T1/T2 rows in the load-flow and short-circuit reports. Then read `ExecuteTransformerT1Fault` in the simulator. The study and the code are telling the same N+1 story in two languages.

## Honest engineering note

Transformer ratings, impedance, and 87T settings in this repository are planning values for a reference design. They are not a factory test report, a relay setting sheet, or a PE-stamped substation package. LTC control, oil containment, fire walls, and utility-side relay coordination still belong on issued-for-construction drawings.

The next chapter leaves the transformer secondary and enters the 34.5 kV fabric: distributed redundancy, 4-to-make-3, and what concurrently maintainable actually means.
