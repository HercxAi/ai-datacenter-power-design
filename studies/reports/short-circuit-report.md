# Short-Circuit Report — Hercx 100 MW AI Data Center

Engineer: Jeffery Scott Olfert  
Study type: Three-phase bolted and single-line-to-ground fault duty  
Software parity: ETAP Short-Circuit / SKM PowerTools IEC 60909 & ANSI C37.010  
Disclaimer: Reference/portfolio simulation, not a PE-stamped construction study.

## Method

1. Convert utility fault MVA, transformer Z% / X/R, and cable ohms to the 100 MVA system base.
2. Reduce the network to a Thevenin impedance at each major bus (normal: T1∥T2).
3. Compute I₃φ = I_base / |Z1| and I_SLG ≈ 3 I_base / |Z1+Z2+Z0| with Z2 = Z1 and Z0 = 0.9 Z1.
4. Asymmetrical peak uses the IEC 60909 κ factor from the bus X/R ratio.
5. Compare symmetrical duty to switchgear AIC and peak to 2.6 × AIC close-and-latch planning margin.

## Results

| Bus | kV | 3φ kA | SLG kA | Peak kA | X/R | AIC kA | Margin % | Duty |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BUS-UTIL-A | 230.000 | 25.05 | 25.91 | 64.55 | 15.0 | 40.0 | 37.4 | PASS |
| BUS-UTIL-B | 230.000 | 25.05 | 25.91 | 64.55 | 15.0 | 40.0 | 37.4 | PASS |
| BUS-T1-HV | 230.000 | 24.74 | 25.59 | 63.57 | 14.5 | 40.0 | 38.2 | PASS |
| BUS-T2-HV | 230.000 | 24.74 | 25.59 | 63.57 | 14.5 | 40.0 | 38.2 | PASS |
| BUS-MV-1 | 34.500 | 32.10 | 33.20 | 86.80 | 32.0 | 40.0 | 19.8 | PASS |
| BUS-MV-2 | 34.500 | 32.10 | 33.20 | 86.80 | 32.0 | 40.0 | 19.8 | PASS |
| BUS-MV-3 | 34.500 | 32.10 | 33.20 | 86.80 | 32.0 | 40.0 | 19.8 | PASS |
| BUS-MV-4 | 34.500 | 32.10 | 33.20 | 86.80 | 32.0 | 40.0 | 19.8 | PASS |
| BUS-GEN | 13.800 | 38.19 | 39.51 | 100.66 | 20.0 | 50.0 | 23.6 | PASS |
| BUS-BESS | 34.500 | 5.36 | 5.55 | 13.44 | 11.3 | 40.0 | 86.6 | PASS |
| BUS-LV-IT | 0.415 | 70.67 | 73.11 | 169.76 | 8.2 | 100.0 | 29.3 | PASS |
| BUS-LV-MECH | 0.480 | 51.14 | 52.91 | 121.61 | 7.6 | 65.0 | 21.3 | PASS |
| BUS-UPS-A | 0.415 | 70.52 | 72.95 | 169.25 | 8.1 | 100.0 | 29.5 | PASS |
| BUS-PDU | 0.415 | 70.31 | 72.73 | 167.13 | 7.6 | 100.0 | 29.7 | PASS |
| BUS-48VDC | 0.048 | 20.83 | 20.83 | 23.96 | 1.5 | 50.0 | 58.3 | PASS |

## Verdict

**PASS:** Every modeled bus is inside its interrupting and peak-duty envelope.

Low-voltage AC buses see the highest kA because fault current scales inversely with voltage.
IT unit-substation transformers (5.75% Z) intentionally limit 415 V duty below 100 kA AIC.
BUS-48VDC is reported as **per-rack** DC prospective current through a current-limited GPU power shelf, not as a plant-wide AC fault.
