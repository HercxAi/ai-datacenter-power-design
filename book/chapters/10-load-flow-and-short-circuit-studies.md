# Chapter 10 — Load Flow and Short-Circuit Studies

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## A one-line without a study is a cartoon

Chapters 2 through 9 walked the physical chain. This chapter is the proof. Load flow asks whether voltages and loadings stay inside limits. Short circuit asks whether breakers can interrupt the fault. Coordination asks whether the right breaker opens first. Arc flash asks what a worker is exposed to if something is still energized.

The physics of power has not changed. Per-unit impedance, Thevenin reduction, and AIC comparison are the same calculations ETAP and SKM have run for decades. Superintelligence helps by making those calculations runnable from the same JSON the one-line binds to, so a rating change is a commit rather than a three-week restudy.

The executable study lives in [`../../studies/`](../../studies/). Methodology parity is in [`../../studies/methodology.md`](../../studies/methodology.md). Run:

```bash
python3 studies/run_study.py
```

The runner reads [`../../studies/model/`](../../studies/model/) and writes the three reports under [`../../studies/reports/`](../../studies/reports/). It exits non-zero if any bus fails AIC or if T2 exceeds 100% loading on the T1 N-1 case.

## The model is the one-line, serialized

| File | What it binds |
| --- | --- |
| [`buses.json`](../../studies/model/buses.json) | 15 buses from `BUS-UTIL-A` to `BUS-48VDC`, 100 MVA base, 60 Hz |
| [`transformers.json`](../../studies/model/transformers.json) | T1, T2, GSU-FARM, BESS-XFMR, IT-XFMR-01 × 40, MECH-XFMR-01 × 8 |
| [`cables.json`](../../studies/model/cables.json) | 230 kV underground, MV ties, IT feeder, 415 V busway, 480 V mech feeder |
| [`generators.json`](../../studies/model/generators.json) | Utility equivalents, 36-unit genset farm, 20 MW BESS |
| [`loads.json`](../../studies/model/loads.json) | 100 MW IT, 17 MW mechanical + house, 48 V DC equivalent |

System base is **100 MVA**. Per-unit math is ordinary: `Z_pu = Z_ohm / Z_base`, `Z_base = kV² / MVA`. Transformer Z% converts to the system base by `Z_sys = Z_pct/100 * S_base / S_rated`.

If a client one-line cannot be reduced to this shape, the study cannot start. That is why the Priority 2 analyzer in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md) spends its first modules on ingestion and a canonical bus-branch schema.

## Load flow: IEEE 141 planning methods

IEEE 141 (the Red Book) is the industrial and commercial power-systems recommended practice this study aims at. The runner is a **transparent radial drop / loss model**, not a full Newton-Raphson unbalanced engine. [`../../studies/methodology.md`](../../studies/methodology.md) says so plainly. It is accurate enough to show why 2 × 125 MVA N+1 transformers, LTC boost, and 4-to-make-3 MV distribution keep bus voltages inside ANSI C84.1 planning bands.

Voltage criteria: **0.95–1.05 pu** at MV/LV buses under N-1.

Five cases:

| Case | What is opened or changed | Result to remember |
| --- | --- | --- |
| `normal` | Dual utility, T1/T2 split, four MV buses | PUE 1.185, losses 1.510 MW, T1/T2 48.7% |
| `n1-utility-a` | Feed A open; T2 / Feed B carry the plant | T2 97.4%, `BUS-PDU` 0.9763 pu |
| `n1-t1` | T1 out; T2 is the N+1 transformer | T2 121.74 MVA, 97.4% |
| `n1-mv-bus` | One 34.5 kV bus isolated | Remaining MV loading 56.8%, `BUS-MV-3` 0 pu |
| `cdu-pump-trip` | CDU P1 tripped; P2 carries the loop | Facility 117.80 MW, PUE 1.178, IT still 100 MW |

Every case in [`../../studies/reports/load-flow-report.md`](../../studies/reports/load-flow-report.md) ends with **PASS**.

Plant power factor on the normal case is **0.961**. IT is 0.97; mechanical loads pull the plant PF down.

### How to read a bus row

Take normal `BUS-MV-1`: **34.500 kV, 1.0305 pu, 103.05%, loading 42.6%**. Voltage is a little high because the utility is at 1.02 pu and the LTC is at +2.5%. Loading is the informational MV share, not a claim that the bus copper is at 42.6% of a nameplate. Transformer loading is the number to defend: T1 at 48.7% normal, T2 at 97.4% N-1.

### Losses and PUE

Normal losses **1.510 MW** are T1 + T2 + IT transformers + mechanical transformers + cable loss + a 0.18 MW allowance in the runner. Facility **118.51 MW** / IT **100.00 MW** = PUE **1.185**. Chapter 9 explained why the dashboard quotes 1.170. The study is the number that includes losses.

## Short circuit: IEC 60909 screen, ANSI C37.010 destination

The short-circuit method in [`../../studies/reports/short-circuit-report.md`](../../studies/reports/short-circuit-report.md):

1. Convert utility fault MVA, transformer Z% / X/R, and cable ohms to the 100 MVA base.
2. Reduce the network to a Thevenin impedance at each major bus (normal: T1 ∥ T2).
3. Compute `I_3φ = I_base / |Z1|` and `I_SLG ≈ 3 I_base / |Z1+Z2+Z0|` with `Z2 = Z1` and `Z0 = 0.9 Z1`.
4. Asymmetrical peak uses the IEC 60909 κ factor from the bus X/R ratio.
5. Compare symmetrical duty to switchgear AIC and peak to 2.6 × AIC close-and-latch planning margin.

ANSI C37.010 would additionally apply a multiplying factor based on contact parting time and local/remote generation. The methodology note records that this runner uses the IEC peak check plus AIC comparison as the **conservative planning screen** before a full commercial study.

Headline duties:

| Bus | 3φ kA | AIC kA | Margin |
| --- | --- | --- | --- |
| `BUS-UTIL-A` | 25.05 | 40 | 37.4% |
| `BUS-MV-1` | 32.10 | 40 | 19.8% |
| `BUS-GEN` | 38.19 | 50 | 23.6% |
| `BUS-BESS` | 5.36 | 40 | 86.6% |
| `BUS-LV-IT` | 70.67 | 100 | 29.3% |
| `BUS-LV-MECH` | 51.14 | 65 | 21.3% |
| `BUS-PDU` | 70.31 | 100 | 29.7% |
| `BUS-48VDC` | 20.83 per rack | 50 | 58.3% |

**PASS:** every modeled bus is inside its interrupting and peak-duty envelope.

MV at 19.8% margin and mechanical LV at 21.3% are the two numbers to watch if the design changes.

## Coordination and the NFPA 70E workflow

[`../../studies/reports/breaker-coordination.md`](../../studies/reports/breaker-coordination.md) documents zones, sample settings, and the 70E sequence. It does **not** compute incident energy. IEEE 1584 labeling is out of scope until an issued-for-construction model exists.

Protective zones, abbreviated:

| Zone | Primary | Backup |
| --- | --- | --- |
| 230 kV utility | 87L / 21 | Utility remote 21/67 |
| Main transformers | 87T, 50/51, 63 | HV/LV overcurrent |
| 34.5 kV bus | 50/51, 50BF, 86 | Upstream transformer 51 |
| 415 V UPS input | 50/51, STS inhibit | MV feeder 51 |
| Rack / 48 V | Electronic trip, shelf OCP | PDU breaker |

Sample settings worth memorizing:

- 87T pickup 0.30 pu, slope 25/40%, unrestrained 8 pu
- 34.5 kV feeder 51: 1,800 A, IEC very inverse, TD 0.30; 50 at 12 kA
- 415 V main 51: 4,000 A
- 27/59: 0.90 / 1.10 pu with 1.0 s UV delay so AI load steps that BESS absorbs do not nuisance-trip
- 86 lockout after 87T or bus differential

NFPA 70E workflow, as this repo maps it:

1. Freeze the model.
2. Run bolted fault duty.
3. Apply protective device clearing times.
4. Compute incident energy and arc-flash boundary per IEEE 1584.
5. Label equipment and write energized-work permit rules.

This repository stops at steps 1–3 plus a documented reminder that step 4 is mandatory before energization. The Priority 2 analyzer spec requires Module 1 to **automate the validation path through IEEE 1584 / NFPA 70E**, including a clear “not labeled” state when clearing times or equipment data are missing, so a client review never silently skips step 4.

## What ETAP and SKM still own

ETAP and SKM remain the language of utilities and authorities having jurisdiction. This runner is the portfolio stand-in: auditable, git-diffable, and fast. Issued-for-construction studies still belong in a commercial package under a licensed engineer of record. The SI-native tool stack specified in `docs/si-oneline-analyzer-spec.md` is meant to sit **in front of** that package: ingest the client one-line, run the planning screen, and produce a discrepancy brief in five minutes, then hand a clean model to ETAP or SKM for the stamp.

## Superintelligence in the study loop

The agile study loop:

1. Change a rating, a length, or a load in JSON.
2. Run `python3 studies/run_study.py`.
3. Read PASS/FAIL and the two tight margins (MV AIC, T2 N-1 loading).
4. Commit the JSON and the regenerated reports together.

Superintelligence compresses step 1: it can propose the change from a one-line discrepancy (“T2 at 97.4% leaves 2.6 points; a 140 MVA transformer restores N+1 margin”). The runner still has to agree. A proposal that cannot survive `run_study.py` is a hallucination.

## What to run

```bash
python3 studies/run_study.py
```

Confirm the JSON summary: `normalPue` ≈ 1.185, `n1T2LoadingPct` ≈ 97.39, `mvFaultKa` ≈ 32.10, `allBreakersPass` true. Then read all three reports end to end once. After that, read them by exception whenever the model changes.

## Honest engineering note

These studies are reference / portfolio simulations. They are not PE-stamped construction calculations, not a utility short-circuit study, and not an NFPA 70E arc-flash label package. The solver is a planning screen. Construction still requires a commercial study, vendor data, and a licensed engineer of record.

The next chapter puts the same plant on a C# SCADA / EPMS: breakers, relays, meters, Modbus TCP, and IEC 61850.
