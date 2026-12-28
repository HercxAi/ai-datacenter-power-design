# Super Intelligence Power

**A Playbook for Designing AI Data Centers with Superintelligence**  
Jeffery Scott Olfert

This folder is the living GitHub edition of the playbook. Every chapter points at a runnable artifact in the companion repository: the [SVG one-line](../diagrams/single-line-diagram.svg), the [study runner](../studies/run_study.py), the [C# SCADA/EPMS simulator](../src/Hercx.PowerSim/), and the [digital twin dashboard](../dashboard/index.html).

Start with the [outline](OUTLINE.md).

## Chapters

1. [From Code to Kilovolts](chapters/01-from-code-to-kilovolts.md)
2. [Utility Interconnection](chapters/02-utility-interconnection.md)
3. [The Substation](chapters/03-the-substation.md)
4. [MV Distribution and Redundancy](chapters/04-mv-distribution-and-redundancy.md)
5. [Generators and BESS](chapters/05-generators-and-bess.md)
6. [UPS, STS, and Transformers](chapters/06-ups-sts-and-transformers.md)
7. [PDUs, RPPs, and Busway](chapters/07-pdus-rpps-and-busway.md)
8. [48 V DC GPU Racks](chapters/08-48v-dc-gpu-racks.md)
9. [Liquid-Cooling Electrical Loads](chapters/09-liquid-cooling-electrical-loads.md)
10. [Load Flow and Short-Circuit Studies](chapters/10-load-flow-and-short-circuit-studies.md)
11. [C# SCADA / EPMS with Modbus TCP and IEC 61850](chapters/11-csharp-scada-epms-modbus-iec61850.md)
12. [Digital Twins, AI Forecasting, and L1–L5 Commissioning](chapters/12-digital-twins-ai-forecasting-commissioning.md)

## Tool-stack specification

- [SI One-Line Analyzer — Module 1](../docs/si-oneline-analyzer-spec.md)

## Run with the book

```bash
python3 studies/run_study.py
dotnet test Hercx.PowerSim.sln
```

Then open [`../dashboard/index.html`](../dashboard/index.html) and exercise the five scenarios.

## Disclaimer

This playbook is a reference / educational design and simulation. It is not a PE-stamped construction drawing set, arc-flash label package, or utility interconnection agreement.
