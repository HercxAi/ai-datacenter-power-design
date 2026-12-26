namespace Hercx.PowerSim.Domain;

/// <summary>
/// ANSI device 52 circuit breaker with racking and lockout semantics used by EPMS interlocking.
/// </summary>
public enum BreakerState
{
    Open,
    Closed,
    Tripped,
    RackedOut,
    Lockout
}

public sealed class Breaker
{
    public Breaker(string id, string ansiDevice, double voltageKv, double interruptingKa, BreakerState initial = BreakerState.Open)
    {
        Id = id;
        AnsiDevice = ansiDevice;
        VoltageKv = voltageKv;
        InterruptingKa = interruptingKa;
        State = initial;
    }

    public string Id { get; }
    public string AnsiDevice { get; }
    public double VoltageKv { get; }
    public double InterruptingKa { get; }
    public BreakerState State { get; private set; }
    public string? LastTripReason { get; private set; }
    public bool IsClosed => State == BreakerState.Closed;
    public bool IsLockout => State == BreakerState.Lockout;

    public bool Close()
    {
        if (State is BreakerState.Lockout or BreakerState.RackedOut or BreakerState.Tripped)
        {
            return false;
        }

        State = BreakerState.Closed;
        return true;
    }

    public bool Open()
    {
        if (State is BreakerState.RackedOut or BreakerState.Lockout)
        {
            return false;
        }

        State = BreakerState.Open;
        return true;
    }

    public void Trip(string reason)
    {
        if (State == BreakerState.RackedOut)
        {
            return;
        }

        LastTripReason = reason;
        State = BreakerState.Tripped;
    }

    public void Lockout(string reason)
    {
        LastTripReason = reason;
        State = BreakerState.Lockout;
    }

    public bool RackOut()
    {
        if (State == BreakerState.Closed)
        {
            return false;
        }

        State = BreakerState.RackedOut;
        return true;
    }

    public bool RackIn()
    {
        if (State != BreakerState.RackedOut)
        {
            return false;
        }

        State = BreakerState.Open;
        return true;
    }

    /// <summary>
    /// Clears a trip or lockout after the initiating fault is isolated and 86 is reset.
    /// </summary>
    public bool Reset()
    {
        if (State is not (BreakerState.Tripped or BreakerState.Lockout))
        {
            return false;
        }

        State = BreakerState.Open;
        LastTripReason = null;
        return true;
    }
}
