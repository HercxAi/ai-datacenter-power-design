# Chapter 11 — C# SCADA / EPMS with Modbus TCP and IEC 61850

**Super Intelligence Power**  
*A Playbook for Designing AI Data Centers with Superintelligence*

Jeffery Scott Olfert

## The one-line has to run

A study proves the plant can carry the load. SCADA and EPMS prove the plant can be **seen and switched**. This repository’s simulator is a .NET 8 library, [`../../src/Hercx.PowerSim/`](../../src/Hercx.PowerSim/), with a host that writes telemetry the dashboard can ingest.

The physics of power has not changed. A breaker is still open or closed. A relay still picks up on current, voltage, or differential. Superintelligence helps by sitting on top of clean telemetry: forecasts, maintenance alerts, and discrepancy detection. Dirty telemetry makes a brilliant model useless.

I have spent 20 years shipping C#/.NET systems. The habits that keep those systems honest — typed state, unit tests, explicit protocols — are the same habits an EPMS needs.

## Solution layout

| Project | Role |
| --- | --- |
| [`Hercx.PowerSim.csproj`](../../src/Hercx.PowerSim/Hercx.PowerSim.csproj) | Domain, simulation, protocols, AI |
| [`Hercx.PowerSim.Host`](../../src/Hercx.PowerSim.Host/Program.cs) | Scenario runner; writes `dashboard/telemetry/live.json` |
| [`Hercx.PowerSim.Tests`](../../tests/Hercx.PowerSim.Tests/) | xUnit suite |

```bash
dotnet test Hercx.PowerSim.sln
dotnet run --project src/Hercx.PowerSim.Host -- UtilityFeedALoss
```

The library targets `net8.0`, nullable enabled, warnings as errors. That is ordinary production discipline applied to a power twin.

## Domain objects

### `Breaker`

[`Breaker.cs`](../../src/Hercx.PowerSim/Domain/Breaker.cs) is ANSI device 52 with racking and lockout. States: `Open`, `Closed`, `Tripped`, `RackedOut`, `Lockout`. `Close()` fails if the breaker is Lockout, RackedOut, or Tripped. `RackOut()` fails if the breaker is Closed. `Reset()` clears Trip or Lockout back to Open.

The simulator instantiates `52-U-A`, `52-U-B`, `52-T1-P`, `52-T1-S`, `52-T2-P`, `52-T2-S`, `52-MV-TIE`, and `ATS-MV`. Those ids match the SVG and the coordination note.

### `ProtectiveRelay`

[`ProtectiveRelay.cs`](../../src/Hercx.PowerSim/Domain/ProtectiveRelay.cs) covers 50, 51, 87T, 27, and 59. Evaluate order is differential first, then instantaneous overcurrent, then time overcurrent, then under/over voltage. `87T-T1` uses differential pickup 0.30 pu. `51-MV-1` uses 12,000 A instantaneous and 1,800 A time pickup, matching the coordination note.

### `PowerMeter`

[`PowerMeter.cs`](../../src/Hercx.PowerSim/Domain/PowerMeter.cs) computes kVA, kVAR, and phase current from kW, PF, and voltage, and stores THD. The plant meter is `MM-MV-1` on `BUS-MV-1`.

### `UpsSystem`, `BessSystem`, `Generator`

Covered in Chapters 5 and 6. The important software property is that each is a state machine with a `Tick(seconds)` method. Time is explicit. Tests advance 15 seconds and assert gensets have paralleled.

### `PlantTelemetry`

[`PlantTelemetry.cs`](../../src/Hercx.PowerSim/Domain/PlantTelemetry.cs) is the EPMS snapshot: scenario, IT / mechanical / facility MW, PUE, utility A/B MW, BESS MW, generator MW, redundancy status, bus list, alerts, and device states. The host serializes this to JSON.

## `PowerPlantSimulator`

[`PowerPlantSimulator.cs`](../../src/Hercx.PowerSim/Simulation/PowerPlantSimulator.cs) is the plant. Constants:

- `DesignItMw = 100.0`
- `DesignMechanicalMw = 14.5`
- `DesignHouseMw = 2.5`
- `GeneratorCount = 36`
- `GeneratorMw = 3.25`

Scenarios: `Normal`, `AiTrainingSpike`, `UtilityFeedALoss`, `TransformerT1Fault`, `CduPumpTrip`. Those five names are the dashboard buttons and the host CLI arguments.

`ApplyScenario` resets a healthy plant, then applies the disturbance. `CaptureTelemetry` maps Modbus registers, builds alerts through `PredictiveMaintenanceEngine`, and returns the snapshot. `ForecastDemand` exposes the forecaster.

Design constants in the simulator (facility 117 MW, PUE 1.17) omit study losses. Chapter 9 and Chapter 10 already drew that boundary. Tests assert facility load in 116–118 MW and PUE in 1.16–1.18.

## Modbus TCP stub

[`ModbusTcpServerStub.cs`](../../src/Hercx.PowerSim/Protocols/ModbusTcpServerStub.cs) is a holding-register map and an MBAP encoder, not a sockets server. Register map (0-based PDU addresses):

| Address | Quantity | Scale |
| --- | --- | --- |
| 0 | Facility kW | / 10 |
| 1 | IT kW | / 10 |
| 2 | Mechanical kW | / 10 |
| 3 | PUE | × 1000 |
| 4 | Utility A kW | / 10 |
| 5 | Utility B kW | / 10 |
| 6 | BESS kW | / 10, signed two’s complement |
| 7 | Generator kW | / 10 |
| 8 | MV bus 1 voltage percent | × 10 |
| 9 | UPS SoC percent | × 10 |

Function code **0x03** reads holding registers. Protocol id is 0. The test `Modbus_maps_facility_kw_and_encodes_mbap_read_response` checks register 0 against scaled facility kW, encodes a 4-register read, and asserts PUE register in 1160–1180.

A real EPMS would put this map on TCP port 502 behind a vendor gateway. The stub exists so the map, the scaling, and the MBAP framing can be tested without hardware. When a client meter uses a different LSB, the discrepancy is a register-map problem, not a physics problem.

## IEC 61850 stub

[`Iec61850Stub.cs`](../../src/Hercx.PowerSim/Protocols/Iec61850Stub.cs) builds logical nodes and a deterministic GOOSE payload. Encoding is UTF-8 for unit tests, **not** a full ASN.1 stack. That limitation is in the source comment and belongs in any client conversation.

| Logical node | Source object | Sample data objects |
| --- | --- | --- |
| XCBR | `Breaker` | `Pos.stVal`, `BlkOpn.stVal`, `CBOpCap.stVal` |
| MMXU | `PowerMeter` | `TotW.mag`, `TotVAr.mag`, `TotPF.mag`, `PPV.phsAB.cVal`, `A.phsA.cVal`, `Hz.mag` |
| PTOC | `ProtectiveRelay` | `Op.general`, `Str.general`, `Op.reason` |

GOOSE trip message fields: `GoCbRef = HERCXLD0/LLN0$GO$gcbTrip`, `GoId = HERCX_GOOSE_TRIP`, dataset `HERCXLD0/LLN0$dsTrip`, `StNum`, `SqNum`, trip flag, breaker id, reason. On T1 fault the simulator publishes a GOOSE trip for `52-T1-S`. The test round-trips encode/decode and asserts the reason survives.

GOOSE is how a substation trip crosses the LAN in milliseconds without a poll cycle. Modbus is how a lot of meters and UPS units still talk. A real EPMS speaks both. This library stubs both so the rest of the software can be written against stable contracts.

## Tests as the commissioning script

Fourteen xUnit tests lock the behavior:

| File | What it locks |
| --- | --- |
| `NormalOperationTests` | 100 MW IT, closed utility breakers, UPS online, BESS idle, meter math |
| `FailoverTests` | Feed A loss sequence; training spike BESS dispatch |
| `RelayAndBreakerTests` | Trip/lockout/reset, 87T + GOOSE, 50/51/27/59, rack-out interlock |
| `ProtocolTests` | Modbus map and MBAP; XCBR / MMXU / PTOC |
| `AiModuleTests` | Forecaster spike and flat load; maintenance thresholds; T1 fault alerts |

If a refactor breaks failover order, CI fails. That is the agile practice this playbook keeps repeating: the sequence a commissioning agent cares about is a test, not a paragraph.

## Where Superintelligence sits

SI does not replace the relay. 87T still trips on differential current. SI sits on the telemetry:

- `DemandForecaster` reads IT history and recommends BESS dispatch.
- `PredictiveMaintenanceEngine` reads hot-spot, DGA, and UPS capacitor health.
- A future one-line analyzer reads the same bus ids and asks whether the live plant still matches the study.

The analyzer spec in [`../../docs/si-oneline-analyzer-spec.md`](../../docs/si-oneline-analyzer-spec.md) requires the canonical C# schema to use these same bus and device ids so a live Modbus poll can be joined to the study model without a translation table invented on site.

## What to run

```bash
dotnet test Hercx.PowerSim.sln
dotnet run --project src/Hercx.PowerSim.Host -- TransformerT1Fault
```

Then open [`../../dashboard/index.html`](../../dashboard/index.html) with `?live=1` if the page is served over HTTP, so it can ingest `telemetry/live.json`.

## Honest engineering note

The Modbus and IEC 61850 implementations are stubs for simulation and tests. They are not certified protocol stacks, not a SCADA cybersecurity package, and not a substitute for vendor ICD/CID files. Relay settings in the simulator are planning values. Issued protection still belongs on relay setting sheets stamped by the engineer of record.

The next chapter closes the loop: digital twin, AI forecasting, predictive maintenance, and L1–L5 commissioning.
