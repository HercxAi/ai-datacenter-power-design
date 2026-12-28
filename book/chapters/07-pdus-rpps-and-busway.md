# Chapter 7 — PDUs, RPPs, and Busway

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## Getting 415 V to the row

Once the STS has picked a UPS path, the remaining job is distribution inside the hall. This is where a lot of white space becomes a cable-tray museum: underfloor whips, overhead ladders, and PDUs parked like furniture. This design uses **PDUs, RPPs, and 415 V overhead sandwich busway**.

The physics of power has not changed. Voltage drop still equals current times impedance. A 4,000 A busway still has a thermal rating. A 120 kW rack still draws about 167 A at 415 V three-phase. Superintelligence helps by treating the row as a graph — STS, PDU, RPP, busway, rack — and re-solving drop and loading when a hall is restacked from 40 kW air-cooled racks to 120 kW liquid-cooled racks.

`BUS-PDU` in [`../../studies/model/buses.json`](../../studies/model/buses.json) is **White-Space PDU / 415 V Busway**, 0.415 kV, **100 kA AIC**, solidly grounded.

## PDU, RPP, busway: three different objects

| Object | Role | What it is not |
| --- | --- | --- |
| PDU | Power distribution unit: transformer or straight 415 V input, panelboards, metering, sometimes a small STS | The UPS |
| RPP | Remote power panel: a downstream panel closer to the row, fed from the PDU | A second UPS |
| Busway | Prefabricated 415 V bus with tap-off boxes along the row | A cable tray full of THHN |

A 120 kW rack does not want a 100-foot whip from a PDU at the end of the hall. It wants a tap-off within a few meters. Overhead sandwich busway puts the copper above the row, keeps the floor clear for liquid-cooling manifolds, and lets a rack move by relocating a tap-off rather than pulling new cable.

The SVG labels the path **PDU / RPP** and **415 V overhead busway**, then into **GPU HALLS 1–4**.

## The busway the study actually models

[`../../studies/model/cables.json`](../../studies/model/cables.json):

| Field | `LV-BUSWAY-IT` |
| --- | --- |
| From / to | `BUS-UPS-A` → `BUS-PDU` |
| Voltage | 0.415 kV |
| Length | 0.045 km (45 m) |
| R / X | 0.028 Ω/km / 0.012 Ω/km |
| Ampacity | 4,000 A |
| Quantity | 40 (one run per IT unit substation) |
| Type | 415 V sandwich overhead busway |

Normal branch loading is **88.7%**. That is the highest branch loading in the normal case, higher than the 230 kV underground at 12.7% and higher than the IT transformers at 85.9%. Busway is the copper that feels a restack first.

The runner computes busway current from IT MW at 0.98 PF, 415 V, divided across 40 runs. At 100 MW that is the 88.7% figure. A training spike to 118 MW would push that loading up by about 18%, which is why the spike is an electrical event on the busway even when the UPS is still online.

## Voltage drop to the rack

Normal:

| Bus | V (pu) | Loading % |
| --- | --- | --- |
| `BUS-UPS-A` | 1.0080 | 78.0 |
| `BUS-PDU` | 0.9929 | 80.0 |
| `BUS-48VDC` | 0.9920 | 83.0 |

N-1 utility A:

| Bus | V (pu) | Loading % |
| --- | --- | --- |
| `BUS-UPS-A` | 0.9917 | 86.0 |
| `BUS-PDU` | 0.9763 | 88.0 |
| `BUS-48VDC` | 0.9920 | 90.0 |

PDU voltage of 0.9763 pu is **97.63%**, still inside the 0.95 pu floor. The 48 V DC bus stays at 0.992 pu because the rack shelves regulate. That is the point of putting regulation at the rack: AC distribution can sag a little; the GPU rail should not.

Fault duty at `BUS-PDU` is **70.31 kA** against **100 kA AIC**, **29.7%** margin. The busway does not create fault current; the upstream transformer impedance does. The busway does add a little impedance, which is why PDU duty is slightly below UPS-A duty (70.52 kA).

## Metering the row

A PDU that cannot report kW, kVAR, PF, THD, voltage, and current is a panelboard with a lock. [`../../src/Hercx.PowerSim/Domain/PowerMeter.cs`](../../src/Hercx.PowerSim/Domain/PowerMeter.cs) is the EPMS meter object: it takes kilowatts, power factor, line-to-line voltage, and THD, then computes kVA, kVAR, and phase current.

The unit test `Power_meter_computes_kva_pf_and_phase_current` uses 415 kW at 0.95 PF and 415 V and expects phase current between 600 and 620 A. That is a 415 kW block, not a full hall, and it is the right scale for a PDU meter.

THD on the MV meter is 4.2% normally and 6.8% on the training spike. GPU rectifiers are the harmonic source. IEEE 519 limits belong at the utility interconnect; the PDU meter is where you see whether a hall restack made the problem worse.

## Restacking is a load-flow case

Air-cooled halls were designed around 8–15 kW racks. AI halls are designed around 120 kW racks. The busway that was comfortable at 40% loading is at 88.7% in this design. The agile move is to treat every restack as a commit:

1. Update rack count and kW in the load model.
2. Re-run load flow. Watch `LV-BUSWAY-IT` loading and `BUS-PDU` voltage.
3. Re-run short circuit. Confirm 100 kA AIC still holds.
4. Update the dashboard’s IT MW and the EPMS meter scales.

Superintelligence can propose the restack — which rows, which tap-offs, which PDU — and then has to prove it against the same runner a human would run. The analyzer spec in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md) requires the ingested one-line to carry busway ampacity and length so that proof is automatic.

## What 2N means at the row

2N at the UPS is wasted if the row is single-path. Dual-corded GPU racks take A and B cords. Single-corded racks need a rack-level STS or a dual-path busway with a transfer at the tap-off. This reference design shows one STS at the UPS output and one busway path to `BUS-PDU`. A construction design would draw the B path explicitly. The redundancy table in [`../../diagrams/single-line-diagram.md`](../../diagrams/single-line-diagram.md) states the planning intent: **UPS 2N / catcher + STS, white-space dual path to the rack.**

When you review a client one-line, the first discrepancy to hunt is a 2N UPS feeding a 1N busway. The five-minute brief should say that in plain language.

## What to run

```bash
python3 studies/run_study.py
# read LV-BUSWAY-IT loading and BUS-PDU voltage in the normal and n1-utility-a cases
```

Open [`../../dashboard/index.html`](../../dashboard/index.html) and confirm `BUS-PDU` appears in the bus table at 0.993 pu / 80% on the normal scenario.

## Honest engineering note

Busway ampacity, 45 m length, and 88.7% loading are planning values for this reference hall. They are not a manufacturer coordination study, a voltage-drop calculation for a specific row layout, or a PE-stamped panel schedule. Tap-off short-circuit ratings and NFPA 70E labels still have to be produced from the issued-for-construction model.

The next chapter is the last AC-to-DC conversion: 120 kW GPU racks and 48 V DC power shelves.
