# ETAP / SKM Methodology Parity Note

**Engineer:** Jeffery Scott Olfert  
**Project:** Hercx 100 MW AI-Era Data Center Power Design  
**Status:** Reference / portfolio study — not a PE-stamped construction calculation.

This note records how `studies/run_study.py` maps onto the commercial workflows a data-center power engineer would run in **ETAP** or **SKM PowerTools**.

## Load flow (IEEE 141)

| Commercial step | This repository |
| --- | --- |
| Build one-line with bus nominal kV | `studies/model/buses.json` |
| Enter transformer Z%, taps, ratings | `studies/model/transformers.json` |
| Enter cable R/X and ampacity | `studies/model/cables.json` |
| Enter lump loads with PF | `studies/model/loads.json` |
| Solve normal and N-1 cases | `python3 studies/run_study.py` |
| Report V pu, branch/transformer loading, losses | `studies/reports/load-flow-report.md` |

The solver is a transparent radial drop / loss model, not a full Newton-Raphson unbalanced engine. It is accurate enough to show why 2 × 125 MVA N+1 transformers, LTC boost, and 4-to-make-3 MV distribution keep bus voltages inside ANSI C84.1 planning bands.

## Short circuit (IEC 60909 / ANSI C37.010)

ETAP and SKM both reduce the network to Thevenin R+jX at the faulted bus, then apply a standard (IEC or ANSI) for DC decrement and peak. This runner:

- Uses utility fault MVA and X/R from `buses.json` / `generators.json`
- Converts transformer Z% to the 100 MVA system base
- Computes 3φ bolted and SLG currents
- Applies the IEC 60909 κ peak factor
- Checks AIC with a pass/fail margin

ANSI C37.010 would additionally apply a multiplying factor based on contact parting time and local/remote generation. For this MV/LV plant the IEC peak check plus AIC comparison is the conservative planning screen used before a full commercial study.

## Protection and NFPA 70E

`studies/reports/breaker-coordination.md` documents zone boundaries, sample 87T / 50/51 / 27/59 settings, and the NFPA 70E sequence. IEEE 1584 incident-energy labeling is explicitly out of scope until an issued-for-construction model exists.

## How to rerun

```bash
python3 studies/run_study.py
```

The runner exits non-zero if any bus fails AIC or if T2 exceeds 100% loading on the T1 N-1 case.
