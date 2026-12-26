using Hercx.PowerSim.Domain;
using Hercx.PowerSim.Protocols;
using Hercx.PowerSim.Simulation;

namespace Hercx.PowerSim.Tests;

public class RelayAndBreakerTests
{
    [Fact]
    public void Breaker_trip_and_lockout_block_reclose_until_reset()
    {
        var breaker = new Breaker("52-T1-S", "52-MV", 34.5, 40, BreakerState.Closed);
        breaker.Trip("87T differential");
        Assert.Equal(BreakerState.Tripped, breaker.State);
        Assert.False(breaker.Close());

        breaker.Lockout("86-T1");
        Assert.True(breaker.IsLockout);
        Assert.False(breaker.Close());
        Assert.False(breaker.Open());

        Assert.True(breaker.Reset());
        Assert.Equal(BreakerState.Open, breaker.State);
        Assert.True(breaker.Close());
    }

    [Fact]
    public void Transformer_87t_trip_locks_out_t1_and_publishes_goose()
    {
        var plant = new PowerPlantSimulator();
        plant.ApplyScenario(PlantScenario.TransformerT1Fault);

        Assert.Equal(BreakerState.Lockout, plant.T1Primary.State);
        Assert.Equal(BreakerState.Lockout, plant.T1Secondary.State);
        Assert.True(plant.T2Secondary.IsClosed);
        Assert.NotNull(plant.LastGooseTrip);
        Assert.True(plant.LastGooseTrip!.Trip);
        Assert.Equal("52-T1-S", plant.LastGooseTrip.BreakerId);

        var goose = plant.Iec61850.EncodeGoose(plant.LastGooseTrip);
        var decoded = plant.Iec61850.DecodeGoose(goose);
        Assert.Equal(plant.LastGooseTrip.Reason, decoded.Reason);
    }

    [Fact]
    public void Relay_50_51_27_59_pickup_paths()
    {
        var relay = new ProtectiveRelay("51-TEST", "FDR", instantaneousPickupA: 5000, timePickupA: 1200);

        var inst = relay.Evaluate(phaseCurrentA: 5200, voltagePu: 1.0);
        Assert.Equal("50", inst!.AnsiCode);

        var timed = relay.Evaluate(phaseCurrentA: 1300, voltagePu: 1.0, timeOvercurrentElapsedSeconds: 0.40);
        Assert.Equal("51", timed!.AnsiCode);

        var under = relay.Evaluate(phaseCurrentA: 200, voltagePu: 0.85);
        Assert.Equal("27", under!.AnsiCode);

        var over = relay.Evaluate(phaseCurrentA: 200, voltagePu: 1.12);
        Assert.Equal("59", over!.AnsiCode);

        var healthy = relay.Evaluate(phaseCurrentA: 200, voltagePu: 1.00);
        Assert.Null(healthy);
    }

    [Fact]
    public void Racked_out_breaker_cannot_close()
    {
        var breaker = new Breaker("52-MV-1", "52-MV", 34.5, 40, BreakerState.Open);
        Assert.True(breaker.RackOut());
        Assert.Equal(BreakerState.RackedOut, breaker.State);
        Assert.False(breaker.Close());
        Assert.True(breaker.RackIn());
        Assert.True(breaker.Close());
    }
}
