# Load Flow Report — Hercx 100 MW AI Data Center

Engineer: Jeffery Scott Olfert  
Study type: Balanced AC load flow, normal and N-1 contingencies  
Software parity: ETAP Load Flow / SKM PowerTools DAPPER (IEEE 141 planning methods)  
Disclaimer: Reference/portfolio simulation, not a PE-stamped construction study.

## Design basis

- Dual 230 kV utility interconnects feeding 2 × 125 MVA, 230/34.5 kV transformers (N+1).
- 34.5 kV distributed redundant / block-redundant 4-to-make-3 switchgear.
- IT design load 100.0 MW at 0.97 PF; mechanical + house 17.0 MW; target PUE ≈ 1.17.
- Voltage criteria: 0.95–1.05 pu at MV/LV buses under N-1 (ANSI C84.1 Range A planning).

## Case: `normal`

- Normal dual-utility, T1/T2 split, four MV buses in service.
- Plant power factor 0.961.

- IT load: **100.00 MW**
- Facility load (incl. losses): **118.51 MW**
- Total losses: **1.510 MW**
- PUE: **1.185**

### Bus voltages

| Bus | kV | V (pu) | V (%) | Loading % |
| --- | --- | --- | --- | --- |
| BUS-UTIL-A | 230.000 | 1.0200 | 102.00 | 48.7 |
| BUS-UTIL-B | 230.000 | 1.0180 | 101.80 | 48.7 |
| BUS-T1-HV | 230.000 | 1.0200 | 102.00 | 48.7 |
| BUS-T2-HV | 230.000 | 1.0180 | 101.80 | 48.7 |
| BUS-MV-1 | 34.500 | 1.0305 | 103.05 | 42.6 |
| BUS-MV-2 | 34.500 | 1.0285 | 102.85 | 42.6 |
| BUS-MV-3 | 34.500 | 1.0285 | 102.85 | 42.6 |
| BUS-MV-4 | 34.500 | 1.0275 | 102.75 | 42.6 |
| BUS-LV-IT | 0.415 | 1.0120 | 101.20 | 85.9 |
| BUS-LV-MECH | 0.480 | 1.0175 | 101.75 | 94.4 |
| BUS-UPS-A | 0.415 | 1.0080 | 100.80 | 78.0 |
| BUS-PDU | 0.415 | 0.9929 | 99.29 | 80.0 |
| BUS-48VDC | 0.048 | 0.9920 | 99.20 | 83.0 |

### Transformer loading

| Transformer | Rated MVA | Through MVA | Loading % | Loss MW |
| --- | --- | --- | --- | --- |
| T1 | 125.0 | 60.87 | 48.7 | 0.136 |
| T2 | 125.0 | 60.87 | 48.7 | 0.136 |
| IT-XFMR-01 | 120.0 | 103.09 | 85.9 | 0.877 |
| MECH-XFMR-01 | 20.0 | 18.89 | 94.4 | 0.180 |

### Branch loading

| Branch | Loading % |
| --- | --- |
| UG-UTIL-A | 12.7 |
| UG-UTIL-B | 12.7 |
| LV-BUSWAY-IT | 88.7 |

**PASS:** Equipment loading and voltages remain inside planning limits for this case.

## Case: `n1-utility-a`

- Utility Feed A open; T2 / Feed B carry the plant. BESS may bridge AI ramps.
- Plant power factor 0.961.

- IT load: **100.00 MW**
- Facility load (incl. losses): **118.66 MW**
- Total losses: **1.660 MW**
- PUE: **1.187**

### Bus voltages

| Bus | kV | V (pu) | V (%) | Loading % |
| --- | --- | --- | --- | --- |
| BUS-UTIL-A | 230.000 | 0.0000 | 0.00 | 0.0 |
| BUS-UTIL-B | 230.000 | 1.0180 | 101.80 | 97.4 |
| BUS-T1-HV | 230.000 | 0.0000 | 0.00 | 0.0 |
| BUS-T2-HV | 230.000 | 1.0179 | 101.79 | 97.4 |
| BUS-MV-1 | 34.500 | 1.0135 | 101.35 | 42.6 |
| BUS-MV-2 | 34.500 | 1.0135 | 101.35 | 42.6 |
| BUS-MV-3 | 34.500 | 1.0125 | 101.25 | 42.6 |
| BUS-MV-4 | 34.500 | 1.0115 | 101.15 | 42.6 |
| BUS-LV-IT | 0.415 | 0.9957 | 99.57 | 85.9 |
| BUS-LV-MECH | 0.480 | 1.0015 | 100.15 | 94.4 |
| BUS-UPS-A | 0.415 | 0.9917 | 99.17 | 86.0 |
| BUS-PDU | 0.415 | 0.9763 | 97.63 | 88.0 |
| BUS-48VDC | 0.048 | 0.9920 | 99.20 | 90.0 |

### Transformer loading

| Transformer | Rated MVA | Through MVA | Loading % | Loss MW |
| --- | --- | --- | --- | --- |
| T1 | 125.0 | 0.00 | 0.0 | 0.062 |
| T2 | 125.0 | 121.74 | 97.4 | 0.356 |
| IT-XFMR-01 | 120.0 | 103.09 | 85.9 | 0.877 |
| MECH-XFMR-01 | 20.0 | 18.89 | 94.4 | 0.180 |

### Branch loading

| Branch | Loading % |
| --- | --- |
| UG-UTIL-A | 0.0 |
| UG-UTIL-B | 25.5 |
| LV-BUSWAY-IT | 88.7 |

**PASS:** Equipment loading and voltages remain inside planning limits for this case.

## Case: `n1-t1`

- T1 out of service; T2 is the remaining N+1 main transformer.
- Plant power factor 0.961.

- IT load: **100.00 MW**
- Facility load (incl. losses): **118.66 MW**
- Total losses: **1.660 MW**
- PUE: **1.187**

### Bus voltages

| Bus | kV | V (pu) | V (%) | Loading % |
| --- | --- | --- | --- | --- |
| BUS-UTIL-A | 230.000 | 1.0200 | 102.00 | 48.7 |
| BUS-UTIL-B | 230.000 | 1.0180 | 101.80 | 97.4 |
| BUS-T1-HV | 230.000 | 1.0200 | 102.00 | 0.0 |
| BUS-T2-HV | 230.000 | 1.0179 | 101.79 | 97.4 |
| BUS-MV-1 | 34.500 | 1.0135 | 101.35 | 42.6 |
| BUS-MV-2 | 34.500 | 1.0135 | 101.35 | 42.6 |
| BUS-MV-3 | 34.500 | 1.0125 | 101.25 | 42.6 |
| BUS-MV-4 | 34.500 | 1.0115 | 101.15 | 42.6 |
| BUS-LV-IT | 0.415 | 0.9957 | 99.57 | 85.9 |
| BUS-LV-MECH | 0.480 | 1.0015 | 100.15 | 94.4 |
| BUS-UPS-A | 0.415 | 0.9917 | 99.17 | 86.0 |
| BUS-PDU | 0.415 | 0.9763 | 97.63 | 88.0 |
| BUS-48VDC | 0.048 | 0.9920 | 99.20 | 90.0 |

### Transformer loading

| Transformer | Rated MVA | Through MVA | Loading % | Loss MW |
| --- | --- | --- | --- | --- |
| T1 | 125.0 | 0.00 | 0.0 | 0.062 |
| T2 | 125.0 | 121.74 | 97.4 | 0.356 |
| IT-XFMR-01 | 120.0 | 103.09 | 85.9 | 0.877 |
| MECH-XFMR-01 | 20.0 | 18.89 | 94.4 | 0.180 |

### Branch loading

| Branch | Loading % |
| --- | --- |
| UG-UTIL-A | 0.0 |
| UG-UTIL-B | 25.5 |
| LV-BUSWAY-IT | 88.7 |

**PASS:** Equipment loading and voltages remain inside planning limits for this case.

## Case: `n1-mv-bus`

- One 34.5 kV bus isolated; 4-to-make-3 topology keeps IT online.
- Plant power factor 0.961.

- IT load: **100.00 MW**
- Facility load (incl. losses): **118.51 MW**
- Total losses: **1.510 MW**
- PUE: **1.185**

### Bus voltages

| Bus | kV | V (pu) | V (%) | Loading % |
| --- | --- | --- | --- | --- |
| BUS-UTIL-A | 230.000 | 1.0200 | 102.00 | 48.7 |
| BUS-UTIL-B | 230.000 | 1.0180 | 101.80 | 48.7 |
| BUS-T1-HV | 230.000 | 1.0200 | 102.00 | 48.7 |
| BUS-T2-HV | 230.000 | 1.0180 | 101.80 | 48.7 |
| BUS-MV-1 | 34.500 | 1.0305 | 103.05 | 56.8 |
| BUS-MV-2 | 34.500 | 1.0285 | 102.85 | 56.8 |
| BUS-MV-3 | 34.500 | 0.0000 | 0.00 | 56.8 |
| BUS-MV-4 | 34.500 | 1.0235 | 102.35 | 56.8 |
| BUS-LV-IT | 0.415 | 1.0079 | 100.79 | 85.9 |
| BUS-LV-MECH | 0.480 | 1.0135 | 101.35 | 94.4 |
| BUS-UPS-A | 0.415 | 1.0039 | 100.39 | 86.0 |
| BUS-PDU | 0.415 | 0.9888 | 98.88 | 88.0 |
| BUS-48VDC | 0.048 | 0.9880 | 98.80 | 90.0 |

### Transformer loading

| Transformer | Rated MVA | Through MVA | Loading % | Loss MW |
| --- | --- | --- | --- | --- |
| T1 | 125.0 | 60.87 | 48.7 | 0.136 |
| T2 | 125.0 | 60.87 | 48.7 | 0.136 |
| IT-XFMR-01 | 120.0 | 103.09 | 85.9 | 0.877 |
| MECH-XFMR-01 | 20.0 | 18.89 | 94.4 | 0.180 |

### Branch loading

| Branch | Loading % |
| --- | --- |
| UG-UTIL-A | 12.7 |
| UG-UTIL-B | 12.7 |
| LV-BUSWAY-IT | 88.7 |

**PASS:** Equipment loading and voltages remain inside planning limits for this case.

## Case: `cdu-pump-trip`

- CDU pump P1 tripped; N+1 pump P2 carries the liquid loop at slightly lower mechanical kW.
- Plant power factor 0.961.

- IT load: **100.00 MW**
- Facility load (incl. losses): **117.80 MW**
- Total losses: **1.496 MW**
- PUE: **1.178**

### Bus voltages

| Bus | kV | V (pu) | V (%) | Loading % |
| --- | --- | --- | --- | --- |
| BUS-UTIL-A | 230.000 | 1.0200 | 102.00 | 48.4 |
| BUS-UTIL-B | 230.000 | 1.0180 | 101.80 | 48.4 |
| BUS-T1-HV | 230.000 | 1.0200 | 102.00 | 48.4 |
| BUS-T2-HV | 230.000 | 1.0180 | 101.80 | 48.4 |
| BUS-MV-1 | 34.500 | 1.0306 | 103.06 | 42.4 |
| BUS-MV-2 | 34.500 | 1.0286 | 102.86 | 42.4 |
| BUS-MV-3 | 34.500 | 1.0286 | 102.86 | 42.4 |
| BUS-MV-4 | 34.500 | 1.0276 | 102.76 | 42.4 |
| BUS-LV-IT | 0.415 | 1.0121 | 101.21 | 85.9 |
| BUS-LV-MECH | 0.480 | 1.0176 | 101.76 | 90.6 |
| BUS-UPS-A | 0.415 | 1.0081 | 100.81 | 86.0 |
| BUS-PDU | 0.415 | 0.9930 | 99.30 | 88.0 |
| BUS-48VDC | 0.048 | 0.9920 | 99.20 | 90.0 |

### Transformer loading

| Transformer | Rated MVA | Through MVA | Loading % | Loss MW |
| --- | --- | --- | --- | --- |
| T1 | 125.0 | 60.50 | 48.4 | 0.135 |
| T2 | 125.0 | 60.50 | 48.4 | 0.135 |
| IT-XFMR-01 | 120.0 | 103.09 | 85.9 | 0.877 |
| MECH-XFMR-01 | 20.0 | 18.11 | 90.6 | 0.168 |

### Branch loading

| Branch | Loading % |
| --- | --- |
| UG-UTIL-A | 12.7 |
| UG-UTIL-B | 12.7 |
| LV-BUSWAY-IT | 88.7 |

**PASS:** Equipment loading and voltages remain inside planning limits for this case.
