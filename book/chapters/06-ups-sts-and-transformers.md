# Chapter 6 — UPS, STS, and Transformers

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## The white-space contract starts at 34.5 kV / 415 V

Everything upstream exists so that a rack sees a stable voltage. This chapter is the step-down: unit-substation transformers, modular UPS, and the static transfer switch that decides which UPS the rack is listening to.

The physics of power has not changed. A 5.75% transformer still limits 415 V fault current. A double-conversion UPS still rectifies, rides a DC link, and inverts. A battery still has ampere-hours. Superintelligence helps by watching UPS load, capacitor health, and transfer events as telemetry rather than as a clipboard round.

The LV panel on [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg) is the picture: **IT-XFMR 3.0 MVA × 40 · 34.5 kV / 415 V · Z=5.75% · 100 kA AIC**, then **UPS-A · 2N PATH**, **UPS-B · CATCHER**, and an **STS** with a **4 ms transfer**.

## Forty 3.0 MVA IT transformers

[`../../studies/model/transformers.json`](../../studies/model/transformers.json) models the IT unit substations as one typical object with quantity 40:

| Field | `IT-XFMR-01` |
| --- | --- |
| Rating | 3.0 MVA each, 120 MVA aggregate |
| Voltage | 34.5 kV / 415 V |
| Vector group | Dyn11 |
| Z% | 5.75 |
| X/R | 8.0 |
| No-load / load loss | 4.2 kW / 24.0 kW each |
| Cooling | KNAN |
| From / to | `BUS-MV-1` → `BUS-LV-IT` |
| Redundancy | N+1 per hall, 2N UPS downstream |

The load-flow report aggregates them:

| Case | Through MVA | Loading | Loss |
| --- | --- | --- | --- |
| normal | 103.09 | 85.9% | 0.877 MW |
| n1-utility-a / n1-t1 | 103.09 | 85.9% | 0.877 MW |

IT load is 100 MW at 0.97 PF, so through-power is 100 / 0.97 ≈ 103.09 MVA. 85.9% of 120 MVA is the planning load. That is tight enough to notice and loose enough to ride a modest training spike. The dashboard spike scenario raises LV IT loading to **91%**.

415 V is the European / IEC-style utilization voltage this design uses for the IT path. Mechanical loads stay on 480 V, which is the North American industrial standard. Mixing the two is deliberate: GPU power supplies commonly accept 415/240 V or 480/277 V, and 415 V line-to-line gives a convenient 240 V line-to-neutral. The mechanical plant stays on 480 V VFDs and chillers that are catalogued that way. Chapter 9 covers the 480 V side.

## Why 5.75% Z is on the IT transformer

Low-voltage fault current is large because voltage is small. The short-circuit report:

| Bus | kV | 3φ kA | AIC | Margin |
| --- | --- | --- | --- | --- |
| `BUS-LV-IT` | 0.415 | 70.67 | 100 | 29.3% |
| `BUS-UPS-A` | 0.415 | 70.52 | 100 | 29.5% |
| `BUS-PDU` | 0.415 | 70.31 | 100 | 29.7% |

The report’s verdict note is the design intent: **IT unit-substation transformers (5.75% Z) intentionally limit 415 V duty below 100 kA AIC.** If a later revision drops Z% to 4% to chase regulation, 70 kA becomes a larger number and the 100 kA switchgear conversation changes.

Planning LV protection from [`../../studies/reports/breaker-coordination.md`](../../studies/reports/breaker-coordination.md): **415 V main 51 pickup 4,000 A; available fault 70.67 kA vs 100 kA AIC.** Selectivity requires the LV breaker to clear a feeder fault before the MV feeder 51 times out.

## 2N UPS and the catcher

2N means two independent UPS paths, each capable of carrying the load. The rack is dual-corded or fed through an STS that can take either path. Losing one UPS module, one UPS bus, or one upstream feed does not drop the IT load.

Catcher is a spare-module pattern inside a modular UPS lineup. If one power module fails, a spare module picks up the share. Catcher is redundancy inside the UPS. 2N is redundancy of the UPS path. This design uses both: UPS-A as the 2N path, UPS-B as the independent catcher source, STS selecting between them.

The simulator’s [`../../src/Hercx.PowerSim/Domain/UpsSystem.cs`](../../src/Hercx.PowerSim/Domain/UpsSystem.cs) models a modular double-conversion UPS:

| Parameter | Value |
| --- | --- |
| Objects | `UPS-A`, `UPS-B` |
| Rating | 2,500 kW each (hall-block equivalent) |
| Battery | 8.0 minutes at full load |
| Modes | Online, Battery, Bypass, Offline |
| Capacitor health | 96% default; UPS-B watched at 82% in the twin |

`SetLoad` on each UPS is `ItLoadMw * 1000 / 80`, so at 100 MW IT each 2,500 kW block sees 1,250 kW, which is 50% load. At the 118 MW spike the same formula yields 1,475 kW, 59% of the block rating. The dashboard’s “UPS load 91%” is a hall-level utilization picture, not the 2,500 kW object’s `LoadPct`. Read both: the C# object is a representative modular block; the dashboard card is the white-space utilization the operator watches.

On battery, SoC drains in proportion to load factor. At 0% the mode becomes Offline. On Online, SoC recovers at 0.05% per second in the model. Those rates are for the twin, not a battery warranty curve.

`PredictiveMaintenanceEngine.EvaluateUps` flags:

- Capacitor health ≤ 85% warning, ≤ 70% critical
- UPS load ≥ 90% warning (limited catcher margin)

The normal dashboard already shows **“UPS-B DC-link capacitor health 82% is trending toward replacement.”** That is a planned maintenance ticket, not an outage.

## Static transfer: 4 ms

An STS transfers the load from the preferred UPS to the alternate in about a quarter cycle. The SVG states **4 ms**. During a UPS-A failure the rack should not see a reboot. During a utility sag the UPS has already gone to battery, so the STS may never move; the UPS inverter is still the source.

`BUS-UPS-A` is named **UPS-A Output / STS Preferred** in [`../../studies/model/buses.json`](../../studies/model/buses.json). Preferred means the STS sits on A until A is unhealthy. Transfer is a protection-and-control event, not a load-flow event. The study reports STS-side voltages; the simulator reports UPS mode.

On Utility Feed A Loss the sequence is UPS to Battery, BESS bridging, then UPS back to Online once Feed B or gensets are stable. The STS stays on the preferred path unless that path itself fails. Dual events — Feed A loss plus UPS-A failure — are the case 2N is built for, and they belong on the commissioning script in Chapter 12.

## Voltage through the UPS path

Normal study voltages:

| Bus | V (pu) |
| --- | --- |
| `BUS-LV-IT` | 1.0120 |
| `BUS-UPS-A` | 1.0080 |
| `BUS-PDU` | 0.9929 |

N-1 utility / T1:

| Bus | V (pu) |
| --- | --- |
| `BUS-LV-IT` | 0.9957 |
| `BUS-UPS-A` | 0.9917 |
| `BUS-PDU` | 0.9763 |

The UPS in double-conversion regulates its output, so a few millipu of input sag does not become rack sag while the UPS is Online or on Battery. Bypass is the exception: in Bypass the rack sees the raw 415 V bus. Bypass is a maintenance state, not a ride-through state.

## Mechanical transformers, briefly

The mechanical plant uses a different typical transformer: `MECH-XFMR-01`, **2.5 MVA × 8 = 20 MVA**, 34.5 kV / 480 V, Dyn11, Z = 5.75%, landing on `BUS-LV-MECH` at **65 kA AIC**. Normal loading is **94.4%**. That number is high on purpose in this reference design: mechanical N+1 is in the pumps and chillers, and the transformer lineup is close to its planning rating. Chapter 9 treats that bus as its own electrical island.

## Superintelligence on the UPS layer

The SI loop here is telemetry plus prediction:

1. Read UPS mode, load, SoC, capacitor health over Modbus or IEC 61850 (Chapter 11).
2. Forecast IT ramp (Chapter 12).
3. If UPS load will cross 90%, say so before the training job starts.
4. If a transfer occurs, record STS source, transfer time, and rack event logs in the same timeline.

Agile practice is to keep those alarms as tests. `Predictive_maintenance_flags_hot_spot_dga_and_ups_capacitors` already locks the 68% capacitor / 92% load case. When a vendor changes the capacitor end-of-life threshold, the test changes in the same commit as the engine.

## What to run

```bash
python3 studies/run_study.py
# confirm BUS-LV-IT 70.67 kA vs 100 kA AIC
dotnet test Hercx.PowerSim.sln --filter "Normal_scenario|Predictive_maintenance"
```

On the dashboard, compare **Normal 100 MW** with **AI Training Spike** and watch UPS / STS state and LV IT loading.

## Honest engineering note

UPS ratings, 8-minute batteries, 4 ms STS transfer, and 5.75% transformer impedance are reference values. They are not a vendor submittal, a battery runtime calculation at end of life, or a PE-stamped coordination study. IEEE 1584 incident energy on the 415 V gear is still required before energization.

The next chapter takes 415 V from the STS output to the row: PDUs, RPPs, and overhead busway.
