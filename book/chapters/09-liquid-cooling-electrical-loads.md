# Chapter 9 — Liquid-Cooling Electrical Loads

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## PUE is an electrical problem

A 120 kW GPU rack turns almost all of its electrical input into heat. That heat has to leave the building. In this design it leaves through liquid: CDUs, chillers, and dry coolers. Those machines are motors, compressors, and fans. They are electrical loads on a dedicated 480 V plant.

The physics of power has not changed. A pump still draws kilowatts. A chiller still has a COP. A tripped motor still drops flow. Superintelligence helps by correlating IT ramp with cooling ramp and by treating a pump trip as a power-system event even when every IT breaker stays closed.

The cooling panel on [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg) is **DEDICATED LIQUID-COOLING ELECTRICAL FEEDS · N+1 PUMPING**, with CDU pumps at 4.2 MW, chillers at 6.8 MW, dry coolers at 3.5 MW, and `BUS-LV-MECH` at 480 V / 65 kA AIC, **separated from IT 2N**.

## The mechanical load list

[`../../studies/model/loads.json`](../../studies/model/loads.json):

| Load | Bus | MW | PF | Notes |
| --- | --- | --- | --- | --- |
| `MECH-CDU` | `BUS-LV-MECH` | 4.2 | 0.90 | CDU pumps, N+1 |
| `MECH-CHILLER` | `BUS-LV-MECH` | 6.8 | 0.88 | Chillers / heat rejection |
| `MECH-DRYCOOL` | `BUS-LV-MECH` | 3.5 | 0.89 | Dry coolers and fans |
| `HOUSE` | `BUS-LV-MECH` | 2.5 | 0.92 | Lighting, controls, fire, security, office |

Mechanical plus house is **17.0 MW**. IT is **100.0 MW**. Facility electrical before losses is **117.0 MW**. Target PUE in the load file is **1.17**. The study’s normal PUE is **1.185** because it adds **1.510 MW** of transformer and cable losses. The simulator and the dashboard use 117.0 MW facility and PUE **1.170** because they do not add those losses. Both numbers are in this repository on purpose. When you quote PUE, say whether losses are included.

## Dedicated 480 V feeds

`MECH-XFMR-01` is **2.5 MVA × 8 = 20 MVA**, 34.5 kV / 480 V, Dyn11, Z = 5.75%, from `BUS-MV-4` to `BUS-LV-MECH`. Normal loading is **94.4%**, through **18.89 MVA**. That is the tightest transformer loading on the normal plant.

`BUS-LV-MECH` fault duty is **51.14 kA** against **65 kA AIC**, **21.3%** margin. Mechanical gear is not the 100 kA IT lineup. Mixing the two AIC ratings on a one-line is a discrepancy the analyzer should flag.

`LV-MECH-FDR` is a 480 V mechanical feeder, 0.060 km, 3,200 A. The study lists it in the cable model; the load-flow branch table currently reports utility cables and IT busway. The feeder still belongs on the one-line because the mechanical plant is not fed from the IT busway.

Separating cooling from IT 2N is a reliability choice. A UPS battery sized for GPUs should not also have to carry chillers for eight minutes. Cooling rides the MV fabric, the mechanical transformers, and N+1 pumps. If cooling needs ride-through, that is a separate UPS or a flywheel conversation, not a silent assumption.

## CDUs, chillers, dry coolers

**CDU (coolant distribution unit).** The CDU is the heat exchanger and pump skid between the facility water loop and the rack loop. This design budgets **4.2 MW** for CDU pumps, N+1. The SVG shows **P1 duty / P2 N+1** and **VFD mechanical feed**. VFDs matter: pump power scales roughly with the cube of speed, so a well-controlled CDU plant draws less than a fixed-speed plant. They also inject harmonics, which is why mechanical PF is 0.90 rather than 0.97.

**Chillers.** **6.8 MW** is the largest mechanical slice. Chillers reject heat when dry coolers cannot, typically on hot days or high IT load. Their PF of 0.88 is the lowest on the load list.

**Dry coolers.** **3.5 MW** of fans and pumps. In a cool climate they carry more of the year. Electrically they are a fleet of smaller motors that still need feeders, VFDs, and overload protection.

**House.** **2.5 MW** is lighting, controls, fire, security, and office. It sits on the mechanical bus in this model because it is facility load, not IT load. PUE counts it in the numerator.

## N+1 pumping and the CDU trip case

The study case `cdu-pump-trip` drops CDU power by 0.7 MW (P1 out, P2 carrying the loop at slightly lower mechanical kW):

| Quantity | Normal | CDU trip |
| --- | --- | --- |
| Facility MW | 118.51 | 117.80 |
| Losses MW | 1.510 | 1.496 |
| PUE | 1.185 | 1.178 |
| `MECH-XFMR-01` loading | 94.4% | 90.6% |
| `BUS-LV-MECH` loading | 94.4% | 90.6% |
| IT MW | 100.00 | 100.00 |

IT electrical stays up. That is the success criterion for the electrical study. It is **not** the success criterion for the hall. If P2 cannot hold flow, rack inlet temperature rises and GPUs throttle or trip. The dashboard CDU scenario says exactly that: **“IT electrical path remains 2N; watch rack inlet temps.”**

The simulator’s `CduPumpTrip` sets `CduPumpHealthy = false` and drops mechanical load from 14.5 MW to 13.7 MW. The alert is **“Critical: CDU-P1 pump trip — N+1 pump CDU-P2 carrying the liquid loop.”** Mechanical bus loading on the twin falls from 72% to 61%.

## Cooling must follow the training ramp

The AI training spike is not only an IT event. The simulator raises mechanical load by **2.4 MW** (14.5 → 16.9). The dashboard spike scenario splits that as CDU 4.8, chillers 7.6, dry coolers 4.5. If the cooling plant cannot follow the IT ramp, the GPUs will throttle even though the electrical buses look healthy.

That coupling is why `DemandForecaster` belongs in the EPMS and why the BMS and EPMS have to share a timeline. A 5-minute IT forecast is also a 5-minute cooling forecast.

## PUE, written so an engineer can audit it

```
PUE = facility MW / IT MW
```

Study normal: 118.51 / 100.00 = **1.185**  
Simulator normal: 117.0 / 100.0 = **1.170**  
Target in `loads.json`: **1.17**

The gap is losses. Anyone quoting 1.17 from the dashboard and 1.185 from the study is looking at two honest numbers with different boundaries. Superintelligence does not get to pick the prettier one. The brief should state the boundary.

## Superintelligence on the cooling plant

The SI loop:

1. Read CDU pump status, VFD speed, flow, and rack inlet temperature.
2. Read IT MW and the training-ramp forecast.
3. If IT is about to step +18 MW, confirm cooling capacity and N+1 pump availability **before** the job starts.
4. On a pump trip, confirm P2 started, confirm flow, and keep IT electrical status separate from thermal status.

Agile practice is to keep the CDU trip as a named scenario in the study, the simulator, the tests, and the dashboard. This repository already does that. A client design that has no pump-trip case is incomplete.

## What to run

```bash
python3 studies/run_study.py
# read Case: cdu-pump-trip
dotnet run --project src/Hercx.PowerSim.Host -- CduPumpTrip
```

Open the dashboard and click **CDU Pump Trip**. Confirm IT stays at 100 MW, mechanical drops, and the critical pump alert appears.

## Honest engineering note

Cooling kilowatts, N+1 pump behavior, and PUE figures in this repository are reference values. They are not a mechanical basis of design, a CFD study, a chiller selection, or a PE-stamped mechanical/electrical package. Thermal ride-through after a pump trip still has to be proved with the actual CDU curves and rack limits.

The next chapter leaves the physical chain and opens the studies: load flow, short circuit, and the IEEE / ANSI / NFPA workflow that makes the one-line believable.
