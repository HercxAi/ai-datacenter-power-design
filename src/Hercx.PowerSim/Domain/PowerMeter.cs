namespace Hercx.PowerSim.Domain;

public sealed class PowerMeterReading
{
    public double Kilowatts { get; init; }
    public double Kilovars { get; init; }
    public double KilovoltAmperes { get; init; }
    public double PowerFactor { get; init; }
    public double TotalHarmonicDistortionPct { get; init; }
    public double VoltageLl { get; init; }
    public double CurrentPhaseA { get; init; }
    public double FrequencyHz { get; init; }
}

/// <summary>
/// Revenue / EPMS power meter. THD is modeled from nonlinear GPU rectifier content.
/// </summary>
public sealed class PowerMeter
{
    public PowerMeter(string id, string busId)
    {
        Id = id;
        BusId = busId;
    }

    public string Id { get; }
    public string BusId { get; }
    public PowerMeterReading LastReading { get; private set; } = new();

    public PowerMeterReading Measure(
        double kilowatts,
        double powerFactor,
        double voltageLl,
        double thdPct,
        double frequencyHz = 60.0)
    {
        var pf = Math.Clamp(powerFactor, 0.01, 1.0);
        var kva = kilowatts / pf;
        var kvar = Math.Sqrt(Math.Max(0.0, (kva * kva) - (kilowatts * kilowatts)));
        var current = voltageLl <= 0.0 ? 0.0 : (kva * 1000.0) / (Math.Sqrt(3.0) * voltageLl);

        LastReading = new PowerMeterReading
        {
            Kilowatts = kilowatts,
            Kilovars = kvar,
            KilovoltAmperes = kva,
            PowerFactor = pf,
            TotalHarmonicDistortionPct = thdPct,
            VoltageLl = voltageLl,
            CurrentPhaseA = current,
            FrequencyHz = frequencyHz
        };
        return LastReading;
    }
}
