using Hercx.PowerSim.Domain;
using Hercx.PowerSim.Simulation;

namespace Hercx.PowerSim.Tests;

public class NormalOperationTests
{
    [Fact]
    public void Normal_scenario_holds_design_load_and_closed_utility_breakers()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.Normal);
        var telemetry = plant.CaptureTelemetry();

        Assert.Equal(100.0, telemetry.ItLoadMw, 3);
        Assert.InRange(telemetry.FacilityLoadMw, 116.0, 118.0);
        Assert.InRange(telemetry.Pue, 1.16, 1.18);
        Assert.True(plant.UtilityA.IsClosed);
        Assert.True(plant.UtilityB.IsClosed);
        Assert.Equal(UpsMode.Online, plant.UpsA.Mode);
        Assert.Equal(BessMode.Idle, plant.Bess.Mode);
        Assert.Contains("N+1", telemetry.RedundancyStatus);
    }

    [Fact]
    public void Power_meter_computes_kva_pf_and_phase_current()
    {
        var meter = new PowerMeter("MM-TEST", "BUS-LV-IT");
        var reading = meter.Measure(kilowatts: 415.0, powerFactor: 0.95, voltageLl: 415.0, thdPct: 4.5);

        Assert.Equal(415.0 / 0.95, reading.KilovoltAmperes, 3);
        Assert.True(reading.Kilovars > 0);
        Assert.InRange(reading.CurrentPhaseA, 600, 620);
        Assert.Equal(4.5, reading.TotalHarmonicDistortionPct);
    }
}
