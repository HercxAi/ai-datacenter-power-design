using Hercx.PowerSim.Ai;
using Hercx.PowerSim.Simulation;

namespace Hercx.PowerSim.Tests;

public class AiModuleTests
{
    [Fact]
    public void Demand_forecaster_detects_training_ramp_and_sets_bess_target()
    {
        var forecaster = new DemandForecaster();
        var forecast = forecaster.Forecast([100, 102, 105, 109, 114, 118]);

        Assert.True(forecast.TrainingSpikeDetected);
        Assert.True(forecast.ForecastItMw > forecast.CurrentItMw);
        Assert.InRange(forecast.BessDispatchTargetMw, 1.0, 20.0);
        Assert.Contains("BESS", forecast.Narrative);
    }

    [Fact]
    public void Demand_forecaster_holds_bess_when_load_is_flat()
    {
        var forecast = new DemandForecaster().Forecast([100.0, 100.1, 99.9, 100.0, 100.2]);
        Assert.False(forecast.TrainingSpikeDetected);
        Assert.Equal(0.0, forecast.BessDispatchTargetMw);
    }

    [Fact]
    public void Predictive_maintenance_flags_hot_spot_dga_and_ups_capacitors()
    {
        var engine = new PredictiveMaintenanceEngine();
        var xfmr = engine.EvaluateTransformers(
        [
            new TransformerHealthSample
            {
                AssetId = "T1",
                HotSpotC = 121.5,
                HydrogenPpm = 140,
                AcetylenePpm = 2.2,
                LoadPct = 96
            }
        ]);

        Assert.Contains(xfmr, a => a.Severity == AlertSeverity.Critical && a.Category == "thermal");
        Assert.Contains(xfmr, a => a.Category == "dga" && a.Severity == AlertSeverity.Critical);
        Assert.Contains(xfmr, a => a.Category == "dga" && a.Severity == AlertSeverity.Warning);

        var ups = engine.EvaluateUps(
        [
            new UpsHealthSample { AssetId = "UPS-B", CapacitorHealthPct = 68, LoadPct = 92, BatterySocPct = 99 }
        ]);
        Assert.Contains(ups, a => a.Category == "ups-capacitor" && a.Severity == AlertSeverity.Critical);
        Assert.Contains(ups, a => a.Category == "ups-load");
    }

    [Fact]
    public void Simulator_emits_maintenance_alerts_on_t1_fault()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.TransformerT1Fault);
        var telemetry = plant.CaptureTelemetry();
        Assert.Contains(telemetry.Alerts, a => a.Contains("Acetylene") || a.Contains("Hot-spot"));
    }
}
