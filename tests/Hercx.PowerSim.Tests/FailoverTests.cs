using Hercx.PowerSim.Domain;
using Hercx.PowerSim.Simulation;

namespace Hercx.PowerSim.Tests;

public class FailoverTests
{
    [Fact]
    public void Utility_feed_a_loss_fails_over_ats_then_bess_then_genset_sync()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.UtilityFeedALoss);

        Assert.False(plant.UtilityAAvailable);
        Assert.Equal(BreakerState.Open, plant.UtilityA.State);
        Assert.True(plant.UtilityB.IsClosed);
        Assert.Equal(UpsMode.Battery, plant.UpsA.Mode);
        Assert.Equal(BessMode.RampSmoothing, plant.Bess.Mode);
        Assert.True(plant.Bess.DispatchMw > 0);
        Assert.Equal(GeneratorState.Cranking, plant.Generators[0].State);

        for (var i = 0; i < 15; i++)
        {
            plant.Tick(1.0);
        }

        Assert.Equal(GeneratorState.Parallel, plant.Generators[0].State);
        Assert.True(plant.Generators[0].OutputMw > 0);
        Assert.Equal(UpsMode.Online, plant.UpsA.Mode);

        var telemetry = plant.CaptureTelemetry();
        Assert.Equal(0, telemetry.UtilityAMw);
        Assert.Contains("N-1", telemetry.RedundancyStatus);
    }

    [Fact]
    public void Ai_training_spike_dispatches_bess_ramp_smoothing()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.AiTrainingSpike);
        var telemetry = plant.CaptureTelemetry();

        Assert.Equal(118.0, telemetry.ItLoadMw, 3);
        Assert.Equal(BessMode.RampSmoothing, plant.Bess.Mode);
        Assert.InRange(plant.Bess.DispatchMw, 0.1, 20.0);
        Assert.True(telemetry.Pue < 1.18);
    }
}
