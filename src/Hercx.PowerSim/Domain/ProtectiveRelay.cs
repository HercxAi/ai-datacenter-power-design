namespace Hercx.PowerSim.Domain;

public enum RelayFunction
{
    InstantaneousOvercurrent, // 50
    TimeOvercurrent,          // 51
    TransformerDifferential,  // 87T
    Undervoltage,             // 27
    Overvoltage               // 59
}

public sealed class RelayTrip
{
    public required string RelayId { get; init; }
    public required RelayFunction Function { get; init; }
    public required string AnsiCode { get; init; }
    public required string Reason { get; init; }
    public required double Measured { get; init; }
    public required double Pickup { get; init; }
}

/// <summary>
/// Simplified multi-function feeder / transformer relay covering 50/51, 87T, and 27/59.
/// </summary>
public sealed class ProtectiveRelay
{
    public ProtectiveRelay(
        string id,
        string protectedAsset,
        double instantaneousPickupA,
        double timePickupA,
        double differentialPickupPu = 0.30,
        double undervoltagePu = 0.90,
        double overvoltagePu = 1.10)
    {
        Id = id;
        ProtectedAsset = protectedAsset;
        InstantaneousPickupA = instantaneousPickupA;
        TimePickupA = timePickupA;
        DifferentialPickupPu = differentialPickupPu;
        UndervoltagePu = undervoltagePu;
        OvervoltagePu = overvoltagePu;
    }

    public string Id { get; }
    public string ProtectedAsset { get; }
    public double InstantaneousPickupA { get; }
    public double TimePickupA { get; }
    public double DifferentialPickupPu { get; }
    public double UndervoltagePu { get; }
    public double OvervoltagePu { get; }
    public bool TimeOvercurrentArmed { get; private set; }
    public RelayTrip? LastTrip { get; private set; }

    public RelayTrip? Evaluate(
        double phaseCurrentA,
        double voltagePu,
        double differentialPu = 0.0,
        double timeOvercurrentElapsedSeconds = 0.0,
        double timeDialSeconds = 0.30)
    {
        if (differentialPu >= DifferentialPickupPu)
        {
            return Latch(RelayFunction.TransformerDifferential, "87T", differentialPu, DifferentialPickupPu,
                $"Transformer differential {differentialPu:F2} pu exceeded {DifferentialPickupPu:F2} pu");
        }

        if (phaseCurrentA >= InstantaneousPickupA)
        {
            return Latch(RelayFunction.InstantaneousOvercurrent, "50", phaseCurrentA, InstantaneousPickupA,
                $"Instantaneous overcurrent {phaseCurrentA:F0} A exceeded {InstantaneousPickupA:F0} A");
        }

        TimeOvercurrentArmed = phaseCurrentA >= TimePickupA;
        if (TimeOvercurrentArmed && timeOvercurrentElapsedSeconds >= timeDialSeconds)
        {
            return Latch(RelayFunction.TimeOvercurrent, "51", phaseCurrentA, TimePickupA,
                $"Time overcurrent {phaseCurrentA:F0} A held {timeOvercurrentElapsedSeconds:F2} s");
        }

        if (voltagePu <= UndervoltagePu)
        {
            return Latch(RelayFunction.Undervoltage, "27", voltagePu, UndervoltagePu,
                $"Undervoltage {voltagePu:F3} pu");
        }

        if (voltagePu >= OvervoltagePu)
        {
            return Latch(RelayFunction.Overvoltage, "59", voltagePu, OvervoltagePu,
                $"Overvoltage {voltagePu:F3} pu");
        }

        LastTrip = null;
        return null;
    }

    private RelayTrip Latch(RelayFunction function, string ansi, double measured, double pickup, string reason)
    {
        LastTrip = new RelayTrip
        {
            RelayId = Id,
            Function = function,
            AnsiCode = ansi,
            Reason = reason,
            Measured = measured,
            Pickup = pickup
        };
        return LastTrip;
    }
}
