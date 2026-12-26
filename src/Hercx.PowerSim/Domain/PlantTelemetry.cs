namespace Hercx.PowerSim.Domain;

public sealed class BusTelemetry
{
    public required string Id { get; init; }
    public required double NominalKv { get; init; }
    public required double VoltagePu { get; init; }
    public required double VoltagePct { get; init; }
    public required double LoadingPct { get; init; }
}

public sealed class PlantTelemetry
{
    public required string Scenario { get; init; }
    public required DateTimeOffset TimestampUtc { get; init; }
    public required double ItLoadMw { get; init; }
    public required double MechanicalLoadMw { get; init; }
    public required double FacilityLoadMw { get; init; }
    public required double Pue { get; init; }
    public required double UtilityAMw { get; init; }
    public required double UtilityBMw { get; init; }
    public required double BessMw { get; init; }
    public required double GeneratorMw { get; init; }
    public required string RedundancyStatus { get; init; }
    public required IReadOnlyList<BusTelemetry> Buses { get; init; }
    public required IReadOnlyList<string> Alerts { get; init; }
    public required IReadOnlyDictionary<string, string> DeviceStates { get; init; }
}
