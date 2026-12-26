namespace Hercx.PowerSim.Domain;

public enum GeneratorState
{
    Standby,
    Cranking,
    Sync,
    Parallel,
    Cooldown,
    Fault
}

/// <summary>
/// 3.25 MW Tier-4F diesel/gas standby generator with sync-check paralleling.
/// </summary>
public sealed class Generator
{
    public Generator(string id, double ratedMw = 3.25)
    {
        Id = id;
        RatedMw = ratedMw;
    }

    public string Id { get; }
    public double RatedMw { get; }
    public GeneratorState State { get; private set; } = GeneratorState.Standby;
    public double OutputMw { get; private set; }
    public double CrankSeconds { get; private set; }
    public double SyncSeconds { get; private set; }

    public void Start()
    {
        if (State is GeneratorState.Standby or GeneratorState.Cooldown)
        {
            State = GeneratorState.Cranking;
            CrankSeconds = 0;
            SyncSeconds = 0;
            OutputMw = 0;
        }
    }

    public void Tick(double seconds, double dispatchMw)
    {
        switch (State)
        {
            case GeneratorState.Cranking:
                CrankSeconds += seconds;
                if (CrankSeconds >= 8.0)
                {
                    State = GeneratorState.Sync;
                }
                break;
            case GeneratorState.Sync:
                SyncSeconds += seconds;
                if (SyncSeconds >= 4.0)
                {
                    State = GeneratorState.Parallel;
                }
                break;
            case GeneratorState.Parallel:
                OutputMw = Math.Clamp(dispatchMw, 0.0, RatedMw);
                break;
            case GeneratorState.Cooldown:
                OutputMw = 0;
                break;
        }
    }

    public void Stop()
    {
        if (State is GeneratorState.Parallel or GeneratorState.Sync or GeneratorState.Cranking)
        {
            State = GeneratorState.Cooldown;
            OutputMw = 0;
        }
        else if (State == GeneratorState.Cooldown)
        {
            State = GeneratorState.Standby;
        }
    }

    public void Fault()
    {
        State = GeneratorState.Fault;
        OutputMw = 0;
    }
}
