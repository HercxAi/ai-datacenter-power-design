# Single-Line Diagram — 100 MW AI Data Center

Reference electrical chain for the Hercx portfolio design by **Jeffery Scott Olfert**.

- Publication SVG: [`single-line-diagram.svg`](single-line-diagram.svg)
- This Mermaid view is also embedded in the root [`README.md`](../README.md)

Voltage colors in the SVG: 230 kV red, 34.5 kV amber, 13.8 kV orange, 415 V teal, 480 V blue, 48 V DC green.

```mermaid
flowchart TB
  subgraph UTIL["230 kV Dual Utility Interconnection"]
    UA["Utility Feed A<br/>230 kV · 10,000 MVA"]
    UB["Utility Feed B<br/>230 kV · 9,500 MVA"]
  end

  subgraph SUB["230 / 34.5 kV Substation · N+1"]
    T1["T1 · 125 MVA<br/>230/34.5 kV · Z=10.5%"]
    T2["T2 · 125 MVA<br/>230/34.5 kV · Z=10.5%"]
  end

  subgraph MV["34.5 kV Distributed Redundant Switchgear · 4-to-make-3"]
    MV1["BUS-MV-1 · 40 kA"]
    MV2["BUS-MV-2 · 40 kA"]
    MV3["BUS-MV-3 · 40 kA"]
    MV4["BUS-MV-4 · 40 kA"]
  end

  subgraph STBY["Standby Power"]
    GEN["36 × 3.25 MW Tier-4F<br/>13.8 kV · 117 MW"]
    GSU["GSU equivalent · 40 MVA"]
    BESS["BESS 20 MW / 40 MWh<br/>AI ramp smoothing"]
  end

  subgraph IT["White Space · 100 MW IT"]
    ITX["40 × 3.0 MVA<br/>34.5 kV / 415 V"]
    UPSA["Modular UPS A · 2N"]
    UPSB["Modular UPS B · Catcher"]
    STS["Static Transfer Switch"]
    PDU["PDU / RPP / 415 V busway"]
    RACK["120 kW GPU racks<br/>48 V DC power shelves"]
  end

  subgraph MECH["Liquid Cooling Electrical Feeds"]
    MX["MECH XFMR<br/>34.5 kV / 480 V"]
    CDU["CDU pumps · N+1"]
    CH["Chillers"]
    DC["Dry coolers"]
  end

  UA --> T1 --> MV1
  UB --> T2 --> MV2
  MV1 --- MV2
  MV2 --- MV3
  MV3 --- MV4
  MV4 --- MV1
  GEN --> GSU --> MV3
  BESS --> MV4
  MV1 --> ITX --> UPSA --> STS --> PDU --> RACK
  ITX --> UPSB --> STS
  MV4 --> MX --> CDU
  MX --> CH
  MX --> DC
```

## Redundancy callouts

| Layer | Topology | Planning intent |
| --- | --- | --- |
| Utility | Dual 230 kV feeds | Survive loss of Feed A or B |
| Substation | 2 × 125 MVA, N+1 | Either transformer carries ~118 MW facility load |
| MV | 4-to-make-3 distributed redundant | Any three 34.5 kV buses carry the IT plant |
| Standby | 36 × 3.25 MW + 20 MW BESS | Tier-4F ride-through; BESS absorbs AI load steps |
| UPS | 2N / catcher + STS | White-space dual path to the rack |
| Cooling | N+1 CDU pumping | Liquid loop survives a pump trip |
