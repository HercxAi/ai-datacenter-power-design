# Power System Studies

Executable ETAP-style load-flow and short-circuit studies for the 100 MW reference design.

## Run

```bash
python3 studies/run_study.py
```

## Inputs

- [`model/buses.json`](model/buses.json)
- [`model/transformers.json`](model/transformers.json)
- [`model/cables.json`](model/cables.json)
- [`model/generators.json`](model/generators.json)
- [`model/loads.json`](model/loads.json)

## Outputs

- [`reports/load-flow-report.md`](reports/load-flow-report.md)
- [`reports/short-circuit-report.md`](reports/short-circuit-report.md)
- [`reports/breaker-coordination.md`](reports/breaker-coordination.md)

See [`methodology.md`](methodology.md) for ETAP / SKM / IEEE / ANSI / NFPA 70E parity notes.
