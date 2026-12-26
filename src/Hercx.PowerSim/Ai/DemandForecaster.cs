namespace Hercx.PowerSim.Ai;

public sealed class DemandForecast
{
    public required double CurrentItMw { get; init; }
    public required double ForecastItMw { get; init; }
    public required double RampMw { get; init; }
    public required bool TrainingSpikeDetected { get; init; }
    public required double BessDispatchTargetMw { get; init; }
    public required string Narrative { get; init; }
}

/// <summary>
/// Forecasts GPU training-cluster ramp spikes from recent IT demand samples
/// and recommends a BESS dispatch target for load-step smoothing.
/// </summary>
public sealed class DemandForecaster
{
    public DemandForecaster(double spikeThresholdMw = 8.0, double bessRatedMw = 20.0)
    {
        SpikeThresholdMw = spikeThresholdMw;
        BessRatedMw = bessRatedMw;
    }

    public double SpikeThresholdMw { get; }
    public double BessRatedMw { get; }

    public DemandForecast Forecast(IReadOnlyList<double> recentItMw, double horizonMinutes = 5.0)
    {
        if (recentItMw.Count == 0)
        {
            throw new ArgumentException("At least one demand sample is required.", nameof(recentItMw));
        }

        var current = recentItMw[^1];
        var slopePerSample = EstimateSlope(recentItMw);
        var samplesAhead = Math.Max(1.0, horizonMinutes); // 1-minute samples
        var forecast = Math.Max(0.0, current + (slopePerSample * samplesAhead));
        var ramp = forecast - recentItMw[0];
        var spike = ramp >= SpikeThresholdMw || slopePerSample * 5.0 >= SpikeThresholdMw;
        var bess = spike ? Math.Clamp(forecast - current + Math.Max(0, ramp - SpikeThresholdMw), 0.0, BessRatedMw) : 0.0;

        var narrative = spike
            ? $"AI training ramp of {ramp:F1} MW projected; dispatch {bess:F1} MW BESS to hold the 34.5 kV bus."
            : $"IT demand stable near {current:F1} MW; BESS remains in reserve.";

        return new DemandForecast
        {
            CurrentItMw = current,
            ForecastItMw = forecast,
            RampMw = ramp,
            TrainingSpikeDetected = spike,
            BessDispatchTargetMw = bess,
            Narrative = narrative
        };
    }

    private static double EstimateSlope(IReadOnlyList<double> samples)
    {
        if (samples.Count < 2)
        {
            return 0.0;
        }

        var n = samples.Count;
        double sumX = 0, sumY = 0, sumXy = 0, sumXx = 0;
        for (var i = 0; i < n; i++)
        {
            sumX += i;
            sumY += samples[i];
            sumXy += i * samples[i];
            sumXx += i * i;
        }

        var denom = (n * sumXx) - (sumX * sumX);
        return Math.Abs(denom) < 1e-9 ? 0.0 : ((n * sumXy) - (sumX * sumY)) / denom;
    }
}
