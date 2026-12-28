# Chapter 8 — 48 V DC GPU Racks

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## The last meter of the plant is a computer power supply

The one-line does not end at the PDU. It ends at the GPU. Modern AI racks take 415 V AC, rectify to a 48 V DC shelf, and distribute high current across the chassis. The electrical designer now owns a fleet of power supplies.

The physics of power has not changed. 120 kW at 48 V is **2,500 A**. Copper cross-section, connector temperature, and shelf current limit still dominate. Superintelligence helps by treating each rack as a metered, current-limited node and by rolling 834 of those nodes up to the 100 MW IT total without losing the per-rack fault story.

`BUS-48VDC` in [`../../studies/model/buses.json`](../../studies/model/buses.json) is **GPU Rack 48 V DC Shelf Bus**, 0.048 kV, **50 kA AIC**, **high-resistance grounded**. The SVG callout is **per-rack 2.5 kA FLC** and **shelf current limit**.

## How 100 MW becomes racks

| Source | Statement |
| --- | --- |
| [`../../studies/model/loads.json`](../../studies/model/loads.json) | Four IT halls at 25.0 MW, PF 0.97; hall 1 notes **208 × 120 kW GPU racks** |
| SVG | **834 × 120 kW racks ≈ 100 MW IT** |
| README | 100 MW across 120 kW GPU racks with 48 V DC power shelves |

208 racks × 120 kW = 24.96 MW, which is the 25 MW hall. Four halls are 832 racks. The SVG’s 834 is the same planning total rounded for the drawing. Either way, the electrical problem is identical: hundreds of 2,500 A DC shelves, not a handful of 15 kW servers.

`GPU-48V-EQ` is a 100 MW DC equivalent on `BUS-48VDC`. The load-flow runner **excludes** `kind: dc-it` from the AC solve and counts the same 100 MW in the four IT halls. That avoids double-counting. The DC bus still appears in the voltage table because the rack rail is part of the chain the operator watches.

## Why 48 V

48 V DC is high enough to keep current manageable compared with 12 V, and low enough to stay in a safety extra-low-voltage neighborhood for much of the chassis work. At 12 V, 120 kW would be 10,000 A. At 48 V it is 2,500 A. At 400 V DC it would be 300 A, which is a different architecture (facility-level DC) that this campus does not use.

The shelves in this design are **rack-level rectifiers**. AC arrives at 415 V. DC stays inside the rack. Facility distribution remains AC through the busway. That choice keeps the white-space gear in the catalog of UPS, STS, PDU, and busway that Chapters 6 and 7 already sized.

## Per-rack fault current is not plant fault current

The short-circuit report is explicit:

> BUS-48VDC is reported as **per-rack** DC prospective current through a current-limited GPU power shelf, not as a plant-wide AC fault.

| Bus | 3φ / DC kA | Peak kA | AIC | Margin |
| --- | --- | --- | --- | --- |
| `BUS-48VDC` | 20.83 | 23.96 | 50.0 | 58.3% |

20.83 kA is the prospective current the study assigns to a rack shelf, with X/R of 1.5 because a rectifier is a poor fault source compared with a transformer. The shelf’s electronic current limit is the real protection. Coordination notes put **electronic trip, shelf OCP** as primary and the **PDU breaker** as backup.

High-resistance grounding on the DC bus limits ground-fault current and lets the plant alarm on a first ground without an immediate trip. That is the same idea as high-resistance grounding on some industrial DC systems: detect, locate, repair, keep the GPUs up.

## Voltage on the DC rail

| Case | `BUS-48VDC` V (pu) | Loading % |
| --- | --- | --- |
| normal | 0.9920 | 83.0 |
| n1-utility-a | 0.9920 | 90.0 |
| n1-mv-bus | 0.9880 | 90.0 |
| CDU pump trip | 0.9920 | 90.0 |

The dashboard normal scenario shows 0.992 pu and 83% loading. The spike scenario shows 0.986 pu and 93% loading. The shelves hold voltage; loading is what moves.

PF 0.97 on the AC side is the rectifier input. The DC side is modeled at PF 1.0 because reactive power is an AC concept. Harmonics live on the AC side and show up as THD on the PDU and MV meters.

## What a 120 kW rack does to the rest of the plant

A 120 kW rack is not just 2,500 A of DC. It is also:

- **415 V AC input** at about 167 A three-phase at 0.97 PF, which is why busway ampacity matters (Chapter 7).
- **Liquid cooling**, because air cannot reject 120 kW from one rack in a dense hall (Chapter 9).
- **A fast load step**, because a training job can take a hall from idle to full in seconds (Chapter 5).
- **A protection domain**, because a shelf fault must stay inside the rack.

Standards written for 5–15 kW air-cooled racks do not fully describe this object. The analyzer spec therefore requires a **100+ kW liquid-cooled rack** stress case: ramp, N-1, and shelf current limit, even where IEEE 141 examples still assume smaller IT loads.

## Telemetry the EPMS should keep per rack

At minimum:

- AC input kW, voltage, current, PF
- DC shelf voltage, current, current-limit flag
- Inlet and outlet coolant temperature (from the CDU loop)
- Shelf alarm: rectifier fail, fan fail, overtemperature

The current simulator aggregates IT at hall level. The dashboard shows `BUS-48VDC` voltage and loading. A later twin would explode hall 1 into 208 rack objects. The bus id and the 2.5 kA FLC are already the contract those objects have to meet.

## Superintelligence at the rack

The SI opportunity at this layer is scale. A human can read one rack. A hall has 208. A campus has 834. An SI-native tool can:

1. Ingest the rack schedule from the one-line or the BIM export.
2. Check that rack kW × count equals the IT hall load in `loads.json`.
3. Check that 120 kW / 48 V = 2,500 A matches the shelf rating on the drawing.
4. Flag any rack still drawn as 15 kW air-cooled on a liquid-cooled hall.

That last check is the discrepancy that wastes a construction cycle. The five-minute brief should catch it before anyone orders busway.

## What to run

```bash
python3 studies/run_study.py
# read BUS-48VDC in load-flow and short-circuit reports
```

Open the dashboard and compare `BUS-48VDC` across Normal, Spike, and Utility Feed A Loss. Voltage stays near 0.99 pu; loading is the signal.

## Honest engineering note

Per-rack 2.5 kA FLC, 20.83 kA prospective DC current, and 48 V shelf behavior are reference values. They are not a GPU OEM power specification, a UL listing, or a PE-stamped DC coordination study. Rack-level arc flash, connector temperature rise, and OEM current-limit curves still have to come from the issued equipment.

The next chapter follows the other half of a 120 kW rack: the liquid-cooling electrical loads that reject the heat.
