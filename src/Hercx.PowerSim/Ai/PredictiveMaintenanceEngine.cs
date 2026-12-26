namespace Hercx.PowerSim.Ai;

public enum AlertSeverity
{
    Info,
    Warning,
    Critical
}

public sealed class MaintenanceAlert
{
    public required string AssetId { get; init; }
    public required string Category { get; init; }
    public required AlertSeverity Severity { get; init; }
    public required string Message { get; init; }
}

public sealed class TransformerHealthSample
{
    public required string AssetId { get; init; }
    public required double HotSpotC { get; init; }
    public required double HydrogenPpm { get; init; }
    public required double AcetylenePpm { get; init; }
    public required double LoadPct { get; init; }
}

public sealed class UpsHealthSample
{
    public required string AssetId { get; init; }
    public required double CapacitorHealthPct { get; init; }
    public required double LoadPct { get; init; }
    public required double BatterySocPct { get; init; }
}

/// <summary>
/// Rule-based predictive maintenance for transformer thermal/DGA signatures and UPS capacitor wear.
/// Thresholds follow typical IEEE C57.104 / OEM guidance, simplified for the digital twin.
/// </summary>
public sealed class PredictiveMaintenanceEngine
{
    public IReadOnlyList<MaintenanceAlert> EvaluateTransformers(IEnumerable<TransformerHealthSample> samples)
    {
        var alerts = new List<MaintenanceAlert>();
        foreach (var sample in samples)
        {
            if (sample.HotSpotC >= 120.0)
            {
                alerts.Add(Alert(sample.AssetId, "thermal", AlertSeverity.Critical,
                    $"Hot-spot {sample.HotSpotC:F1} °C exceeds 120 °C emergency limit at {sample.LoadPct:F0}% load."));
            }
            else if (sample.HotSpotC >= 110.0)
            {
                alerts.Add(Alert(sample.AssetId, "thermal", AlertSeverity.Warning,
                    $"Hot-spot {sample.HotSpotC:F1} °C is above the 110 °C watch threshold."));
            }

            if (sample.AcetylenePpm >= 1.0)
            {
                alerts.Add(Alert(sample.AssetId, "dga", AlertSeverity.Critical,
                    $"Acetylene {sample.AcetylenePpm:F1} ppm indicates possible arcing (IEEE C57.104 watch)."));
            }

            if (sample.HydrogenPpm >= 100.0)
            {
                alerts.Add(Alert(sample.AssetId, "dga", AlertSeverity.Warning,
                    $"Hydrogen {sample.HydrogenPpm:F0} ppm is elevated; schedule DGA confirmation."));
            }
        }

        return alerts;
    }

    public IReadOnlyList<MaintenanceAlert> EvaluateUps(IEnumerable<UpsHealthSample> samples)
    {
        var alerts = new List<MaintenanceAlert>();
        foreach (var sample in samples)
        {
            if (sample.CapacitorHealthPct <= 70.0)
            {
                alerts.Add(Alert(sample.AssetId, "ups-capacitor", AlertSeverity.Critical,
                    $"DC-link capacitor health {sample.CapacitorHealthPct:F0}% — replace before the next training campaign."));
            }
            else if (sample.CapacitorHealthPct <= 85.0)
            {
                alerts.Add(Alert(sample.AssetId, "ups-capacitor", AlertSeverity.Warning,
                    $"DC-link capacitor health {sample.CapacitorHealthPct:F0}% is trending toward replacement."));
            }

            if (sample.LoadPct >= 90.0)
            {
                alerts.Add(Alert(sample.AssetId, "ups-load", AlertSeverity.Warning,
                    $"UPS load {sample.LoadPct:F0}% leaves limited catcher margin."));
            }
        }

        return alerts;
    }

    private static MaintenanceAlert Alert(string asset, string category, AlertSeverity severity, string message) =>
        new()
        {
            AssetId = asset,
            Category = category,
            Severity = severity,
            Message = message
        };
}
