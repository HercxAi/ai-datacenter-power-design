# Breaker Coordination Note — Hercx 100 MW AI Data Center

Engineer: Jeffery Scott Olfert  
Workflow parity: ETAP Star / SKM CAPTOR time-current coordination + NFPA 70E arc-flash inputs  
Disclaimer: Reference/portfolio simulation, not a PE-stamped construction study.

## Protective zones

| Zone | Devices | Primary protection | Backup |
| --- | --- | --- | --- |
| 230 kV utility | 52-U-A / 52-U-B, 87L / 21 | Line differential / distance | Utility remote 21/67 |
| Main transformers | 87T-T1 / 87T-T2, 50/51, 63 | Transformer differential | HV/LV overcurrent |
| 34.5 kV bus | 50/51, 50BF, 86 | Bus differential / feeder OC | Upstream transformer 51 |
| 415 V UPS input | 50/51, STS inhibit | LV main OC | MV feeder 51 |
| Rack / 48 V | Electronic trip, shelf OCP | DC shelf protection | PDU breaker |

## Sample settings (planning)

- **87T:** pickup 0.30 pu, slope 25/40%, unrestrained 8 pu. Fault duty at BUS-MV-1 is 32.10 kA.
- **34.5 kV feeder 51:** pickup 1800 A, IEC very inverse, TD 0.30; 50 pickup 12 kA, below 40 kA AIC.
- **415 V main 51:** pickup 4000 A; available fault 70.67 kA vs 100 kA AIC.
- **27/59:** 0.90 / 1.10 pu with 1.0 s UV delay to ride through AI load steps that BESS is meant to absorb.
- **Lockout 86:** 87T or bus differential trips and lockout both sides of the affected transformer (see C# relay tests).

## Selectivity statement

Time-current curves are coordinated so a 415 V feeder fault is cleared by the LV breaker before the MV feeder 51 times out, and an MV feeder fault is cleared before transformer 51. Differential zones trip without intentional delay. Arc-flash incident energy is **not** calculated here; NFPA 70E labeling still requires a full IEEE 1584 study on the issued-for-construction model.

## NFPA 70E workflow (parity)

1. Freeze the ETAP/SKM model (this JSON model is the portfolio stand-in).
2. Run bolted fault duty (this report).
3. Apply protective device clearing times from the coordination study.
4. Compute incident energy and arc-flash boundary per IEEE 1584.
5. Label equipment and write the energized-work permit rules.

This repository stops at steps 1–3 plus a documented reminder that step 4 is mandatory before energization.
