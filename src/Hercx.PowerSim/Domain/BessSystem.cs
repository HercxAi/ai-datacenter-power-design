namespace Hercx.PowerSim.Domain;

public enum BessMode
{
    Idle,
    PeakShaving,
    RampSmoothing,
    Charging,
    Fault
}

/// <summary>
/// 20 MW / 40 MWh BESS used to absorb AI training load-steps before gensets arrive.
/// </summary>
public sealed class BessSystem
{
    public BessSystem(double ratedMw = 20.0, double ratedMwh = 40.0)
    {
        RatedMw = ratedMw;
        RatedMwh = ratedMwh;
        StateOfChargePct = 85.0;
    }

    public double RatedMw { get; }
    public double RatedMwh { get; }
    public BessMode Mode { get; private set; } = BessMode.Idle;
    public double DispatchMw { get; private set; }
    public double StateOfChargePct { get; private set; }

    public void Dispatch(BessMode mode, double mw)
    {
        Mode = mode;
        var limited = Math.Clamp(mw, -RatedMw, RatedMw);
        if (mode == BessMode.Charging)
        {
            DispatchMw = -Math.Abs(limited);
        }
        else if (mode is BessMode.Idle or BessMode.Fault)
        {
            DispatchMw = 0;
            Mode = mode;
        }
        else
        {
            DispatchMw = Math.Abs(limited);
        }
    }

    public void Tick(double seconds)
    {
        if (RatedMwh <= 0)
        {
            return;
        }

        var deltaMwh = DispatchMw * (seconds / 3600.0);
        var socDelta = 100.0 * deltaMwh / RatedMwh;
        StateOfChargePct = Math.Clamp(StateOfChargePct - socDelta, 0.0, 100.0);

        if (StateOfChargePct <= 5.0 && DispatchMw > 0)
        {
            Dispatch(BessMode.Idle, 0);
        }
    }
}
