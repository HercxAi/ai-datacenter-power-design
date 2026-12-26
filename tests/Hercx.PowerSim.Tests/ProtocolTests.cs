using Hercx.PowerSim.Domain;
using Hercx.PowerSim.Protocols;
using Hercx.PowerSim.Simulation;

namespace Hercx.PowerSim.Tests;

public class ProtocolTests
{
    [Fact]
    public void Modbus_maps_facility_kw_and_encodes_mbap_read_response()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.Normal);
        var telemetry = plant.CaptureTelemetry();

        var expectedFacility = ModbusTcpServerStub.Scale(telemetry.FacilityLoadMw * 1000.0, 0.1);
        Assert.Equal(expectedFacility, plant.Modbus.ReadHolding(0));

        var frame = plant.Modbus.EncodeReadHoldingResponse(transactionId: 7, unitId: 1, startAddress: 0, quantity: 4);
        Assert.Equal(0x00, frame[2]);
        Assert.Equal(0x00, frame[3]);
        Assert.Equal(0x03, frame[7]);
        Assert.Equal(8, frame[8]);
        Assert.Equal(17, frame.Length);

        var pueRegister = plant.Modbus.ReadHolding(3);
        Assert.InRange(pueRegister, 1160, 1180);
    }

    [Fact]
    public void Iec61850_logical_nodes_reflect_breaker_meter_and_relay()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.Normal);
        plant.CaptureTelemetry();

        var xcbr = plant.Iec61850.CreateXcbr(plant.UtilityA);
        Assert.Equal("XCBR", xcbr.LnClass);
        Assert.Equal("closed", xcbr.DataObjects["Pos.stVal"]);

        var mmxu = plant.Iec61850.CreateMmxu(plant.MvMeter);
        Assert.Equal("MMXU", mmxu.LnClass);
        Assert.True(double.Parse(mmxu.DataObjects["TotW.mag"]) > 0);

        plant.FeederRelay.Evaluate(phaseCurrentA: 13000, voltagePu: 1.0);
        var ptoc = plant.Iec61850.CreatePtoc(plant.FeederRelay);
        Assert.Equal("PTOC", ptoc.LnClass);
        Assert.Equal("true", ptoc.DataObjects["Op.general"]);
    }
}
