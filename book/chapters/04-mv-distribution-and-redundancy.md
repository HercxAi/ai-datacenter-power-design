# Chapter 4 — MV Distribution and Redundancy

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## Medium voltage is how 100 MW moves without comic copper

At 415 V, 100 MW is about 139 kA. At 34.5 kV, the same power is about 1.7 kA. That is why the plant leaves the transformer secondary on medium voltage and stays there until the unit substations at the hall.

The physics of power has not changed. Current still falls as voltage rises. Cable ampacity still has a thermal limit. A bus still has an AIC rating. Superintelligence helps by enumerating switching states — which bus is isolated, which tie is closed, which feeder moved — and re-solving voltage and loading for each state before anyone racks a breaker.

The MV panel on [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg) is labeled **34.5 kV MV SWITCHGEAR · DISTRIBUTED REDUNDANT / BLOCK REDUNDANT · 4-TO-MAKE-3 · 40 kA AIC**. The four buses are `BUS-MV-1`, `BUS-MV-2`, `BUS-MV-3`, and `BUS-MV-4`.

## Four buses, three required

4-to-make-3 means the IT plant is designed so that **any three of the four 34.5 kV buses can carry the full 100 MW**. The fourth bus can be isolated for maintenance, inspection, or a fault without dropping the hall. That is concurrent maintainability in one sentence.

The ties that make the quorum real are in [`../../studies/model/cables.json`](../../studies/model/cables.json):

| Tie | From | To | Length | Ampacity |
| --- | --- | --- | --- | --- |
| `MV-TIE-12` | `BUS-MV-1` | `BUS-MV-2` | 0.08 km | 2,500 A |
| `MV-TIE-23` | `BUS-MV-2` | `BUS-MV-3` | 0.08 km | 2,500 A |
| `MV-TIE-34` | `BUS-MV-3` | `BUS-MV-4` | 0.08 km | 2,500 A |
| `MV-TIE-41` | `BUS-MV-4` | `BUS-MV-1` | 0.10 km | 2,500 A |

The ring is closed. `BUS-MV-1` is not a dead-end fed only by T1. If T1 is out, `BUS-MV-1` is fed through the ties from the rest of the fabric, which is why the `n1-t1` load flow still shows `BUS-MV-1` at **1.0135 pu**.

All four MV buses are **34.5 kV**, **40 kA AIC**, **low-resistance grounded** ([`../../studies/model/buses.json`](../../studies/model/buses.json)).

## Normal voltages and the isolated-bus case

Normal load flow ([`../../studies/reports/load-flow-report.md`](../../studies/reports/load-flow-report.md)):

| Bus | V (pu) | Loading % |
| --- | --- | --- |
| `BUS-MV-1` | 1.0305 | 42.6 |
| `BUS-MV-2` | 1.0285 | 42.6 |
| `BUS-MV-3` | 1.0285 | 42.6 |
| `BUS-MV-4` | 1.0275 | 42.6 |

The small voltage gradient from MV-1 to MV-4 is the LTC-boosted transformer secondary minus a little drop across the fabric. Loading in the mid-40s is the normal split.

The `n1-mv-bus` case isolates one 34.5 kV bus. The report takes `BUS-MV-3` to **0.000 pu** and raises remaining-bus loading to **56.8%**:

| Bus | V (pu) | Loading % |
| --- | --- | --- |
| `BUS-MV-1` | 1.0305 | 56.8 |
| `BUS-MV-2` | 1.0285 | 56.8 |
| `BUS-MV-3` | 0.0000 | 56.8 (isolated) |
| `BUS-MV-4` | 1.0235 | 56.8 |

IT stays at 100 MW. Facility load stays at 118.51 MW. PUE stays at 1.185. `BUS-PDU` is **0.9888 pu**. The plant absorbed a bus outage with a 4 millipu extra drop on the remaining fabric (`v_mv -= 0.004` in the runner) and a higher share on the three survivors.

That is the study form of 4-to-make-3. The operational form is a switching order: open the bus main, open the ties that bound the isolated section, rack out the breaker, and confirm the remaining three buses still hold voltage. The simulator’s `Breaker.RackOut()` refuses to rack a closed breaker, which is the same interlock the switchgear enforces with a mechanical shutter.

## Distributed redundant versus block redundant

These two phrases get used interchangeably on marketing one-lines. They are different operating pictures.

**Block redundant** means a complete spare path: a spare transformer, a spare UPS block, a spare bus that sits dark until needed. Catcher UPS in Chapter 6 is block redundancy at low voltage.

**Distributed redundant** means the load is spread across several active paths, and the survivors pick up the share when one path is lost. The 4-to-make-3 MV fabric is distributed redundancy. No bus is a dedicated spare. Every bus is normally carrying load. Isolation of one bus redistributes that load.

This campus uses both ideas at different layers:

| Layer | Pattern | Evidence in this repo |
| --- | --- | --- |
| Utility | Dual source | Feed A / Feed B |
| Substation | N+1 block | T1 / T2, either carries the plant |
| MV | Distributed 4-to-make-3 | Any three of four buses |
| UPS | 2N plus catcher | UPS-A path and UPS-B path |
| Cooling | N+1 pumps | CDU-P1 / CDU-P2 |

A software reader can treat 4-to-make-3 as a quorum of three. Writes (load) succeed as long as three replicas (buses) are healthy. The study is the consistency check.

## Fault duty on the MV fabric

[`../../studies/reports/short-circuit-report.md`](../../studies/reports/short-circuit-report.md) reports the same duty on all four MV buses in the normal parallel-transformer case:

| Bus | 3φ kA | SLG kA | Peak kA | X/R | AIC | Margin |
| --- | --- | --- | --- | --- | --- | --- |
| `BUS-MV-1` … `BUS-MV-4` | 32.10 | 33.20 | 86.80 | 32.0 | 40.0 | 19.8% |

19.8% margin is the tightest AC margin on the plant except the mechanical 480 V bus at 21.3%. MV AIC is a first-order design constraint. Adding a fifth source, lowering transformer Z%, or paralleling generators onto the MV bus all move this number.

The planning feeder settings in [`../../studies/reports/breaker-coordination.md`](../../studies/reports/breaker-coordination.md):

- **34.5 kV feeder 51:** pickup 1,800 A, IEC very inverse, TD 0.30
- **50 pickup:** 12 kA, below the 40 kA AIC
- Backup: upstream transformer 51
- Bus zone: 50/51, 50BF (breaker failure), 86 lockout

The simulator’s feeder relay is `51-MV-1` with instantaneous pickup 12,000 A and time pickup 1,800 A, matching that note. `Relay_50_51_27_59_pickup_paths` in the test project proves the 50/51/27/59 evaluate paths on a standalone relay.

## Concurrently maintainable, in practice

“Concurrently maintainable” means a trained crew can isolate, rack out, inspect, and restore one redundant element while the IT load stays up. It does **not** mean the plant is immune to operator error.

A maintainable MV procedure on this fabric looks like:

1. Confirm three other buses are healthy and T1/T2 are both in service, or that the remaining transformer can carry N-1.
2. Transfer IT and mechanical feeders off the bus to be isolated, or confirm those feeders are dual-sourced downstream.
3. Open the bus main and the bounding ties.
4. Verify absence of voltage.
5. Rack out. `Racked_out_breaker_cannot_close` is the unit test for the last interlock.
6. Perform the work.
7. Reverse the order. Close only after rack-in and lockout reset.

The dashboard scenario set does not yet include an isolated MV bus button; the study case `n1-mv-bus` is the artifact to read. The simulator’s `52-MV-TIE` and `ATS-MV` breakers are the switching objects that a later twin scenario would animate.

## What Superintelligence adds to MV design

The combinatorial problem on a four-bus ring is small enough for a human and large enough to get wrong at 2 a.m. Isolate MV-3 with T1 already out. Isolate MV-1 during a Feed A outage. Close a tie onto a faulted bus. Each of those is a load-flow case.

An SI-native analyzer should generate the switching-state matrix automatically from the one-line: every single bus isolation, every single tie open, every N-1 transformer, every N-1 utility. For each state it should report min bus voltage, max branch loading, and AIC margin. The five-minute executive brief in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md) is that matrix, reduced to the discrepancies that matter.

Agile practice is to keep that matrix in git next to the one-line. When a feeder moves from `BUS-MV-1` to `BUS-MV-4`, the next commit re-runs `python3 studies/run_study.py` and the N-1 MV case either still passes or it does not.

## What to run

```bash
python3 studies/run_study.py
# read Case: n1-mv-bus in studies/reports/load-flow-report.md
dotnet test Hercx.PowerSim.sln --filter Racked_out
```

Trace `BUS-MV-1` on the SVG from `52-T1-S` through the ties. Then find the same bus id in `studies/model/buses.json` and in the dashboard bus table.

## Honest engineering note

4-to-make-3 in this repository is a planning topology with a transparent N-1 bus isolation case. It is not a switching procedure, an arc-flash label, or a PE-stamped protection scheme. Real concurrent maintenance still requires a written switching order, NFPA 70E PPE, and a licensed engineer of record.

The next chapter adds the standby sources that hang on this fabric: 36 × 3.25 MW generators on `BUS-MV-3` and a 20 MW / 40 MWh BESS on `BUS-MV-4`.
