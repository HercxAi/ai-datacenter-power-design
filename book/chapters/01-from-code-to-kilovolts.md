# Chapter 1 — From Code to Kilovolts

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## The plant is a distributed system that happens to obey Maxwell

If you have spent a career in software, you already know how to think about this building. A 100 MW AI hall is a latency-sensitive, failure-prone, capacity-constrained system with hard real-time edges. The difference is that the packets are megawatts, the retries are breakers, and a split-brain event can melt copper.

The physics of power has not changed. Voltage still equals current times impedance. A transformer still has a percent impedance that limits fault current and causes voltage drop. A UPS still has a finite battery. Heat still has to leave the rack. Superintelligence does not repeal those laws. It lets a designer search more topologies, catch more N-1 mistakes, and keep a living model honest.

That is the thesis of this playbook: apply Superintelligence to make the electrical design better, and combine it with 20 years of iterative agile engineering that traditional power engineering workflows lack. The one-line is no longer a PDF that ages in a drawer. It is a contract that the simulator, the study runner, and the dashboard can all execute.

## Mapping the instincts you already have

| Software instinct | Power-system counterpart in this repo |
| --- | --- |
| Service dependency graph | Single-line diagram from 230 kV to 48 V DC |
| Health checks and SLOs | Bus voltage pu, loading %, PUE |
| Circuit breaker pattern | Actual ANSI 52 breakers, plus 86 lockout |
| Retry with backoff | UPS battery, BESS bridge, then genset sync |
| Schema / IDL | Modbus register map and IEC 61850 logical nodes |
| Load test | AI training spike of +18 MW |
| Chaos drill | Utility Feed A loss, T1 fault, CDU pump trip |
| Observability | EPMS meters: kW, kVAR, PF, THD, V_LL, I_phase |

Open [`../../diagrams/single-line-diagram.svg`](../../diagrams/single-line-diagram.svg) and read it the way you would read an architecture diagram. Dual utility feeds are multi-region ingress. T1 and T2 are N+1 primary stores. The 34.5 kV 4-to-make-3 fabric is a quorum: any three buses carry the plant. The BESS is a write-ahead buffer for GPU ramp spikes. The 48 V shelf is the process runtime.

## A first walk down the chain

1. **230 kV dual utility.** Two independent sources. If Feed A disappears, the plant must notice, transfer, and keep the GPUs fed.
2. **125 MVA transformers.** They change voltage and, because of impedance, they also set fault duty and voltage drop. N+1 means one transformer can carry the facility.
3. **34.5 kV switchgear.** Medium voltage is how you move 100 MW without comically large copper. Distributed redundancy is how you maintain a bus without shutting the hall.
4. **Standby generation and BESS.** Generators are the long-duration backup. The 20 MW / 40 MWh battery is the shock absorber for AI load steps that generators cannot follow in milliseconds.
5. **415 V / 480 V, UPS, STS, PDU, busway.** This is the white-space contract. 2N means two paths. Catcher means a spare module can pick up a failed one. STS means the rack sees a transfer in milliseconds.
6. **48 V DC shelves.** Modern GPU racks rectify 415 V to 48 V at the rack. The electrical designer now owns a fleet of high-current DC power supplies.
7. **Liquid cooling feeds.** CDUs, chillers, and dry coolers are electrical loads. A pump trip is a power-system event even when every IT breaker stays closed.

## What to run before Chapter 2

```bash
python3 studies/run_study.py
dotnet test Hercx.PowerSim.sln
# then open dashboard/index.html and click “Utility Feed A Loss”
```

Watch the failover order the simulator encodes: ATS to the surviving utility, UPS on battery, BESS bridging, gensets cranking and synchronizing. That sequence is the same story a commissioning agent tells on the floor. In this repository it is also a unit test.

## What this chapter is not

It is not a substitute for a PE-stamped design, a utility study, or an NFPA 70E arc-flash label. It is the on-ramp: enough electrical truth for a software engineer to stop treating the data center as “someone else’s facilities problem,” and enough software discipline for the power design to keep improving after the first one-line is drawn.

The next chapter starts where every real project starts: the utility interconnect, and the fault current the grid is willing to deliver. Continue with [Chapter 2 — Utility Interconnection](02-utility-interconnection.md).
