namespace Hercx.PowerSim.Domain;

public enum UpsMode
{
    Online,
    Battery,
    Bypass,
    Offline
}

/// <summary>
/// Modular double-conversion UPS used in 2N / catcher white-space blocks.
/// </summary>
public sealed class UpsSystem
{
    public UpsSystem(string id, double ratedKw, double batteryMinutesAtFullLoad = 8.0)
    {
        Id = id;
        RatedKw = ratedKw;
        BatteryMinutesAtFullLoad = batteryMinutesAtFullLoad;
        StateOfChargePct = 100.0;
        Mode = UpsMode.Online;
    }

    public string Id { get; }
    public double RatedKw { get; }
    public double BatteryMinutesAtFullLoad { get; }
    public UpsMode Mode { get; private set; }
    public double LoadKw { get; private set; }
    public double LoadPct => RatedKw <= 0 ? 0 : 100.0 * LoadKw / RatedKw;
    public double StateOfChargePct { get; private set; }
    public double CapacitorHealthPct { get; set; } = 96.0;

    public void SetLoad(double loadKw) => LoadKw = Math.Max(0.0, loadKw);

    public void TransferToBattery()
    {
        if (Mode != UpsMode.Offline)
        {
            Mode = UpsMode.Battery;
        }
    }

    public void TransferToOnline()
    {
        Mode = UpsMode.Online;
    }

    public void TransferToBypass()
    {
        Mode = UpsMode.Bypass;
    }

    public void Tick(double seconds)
    {
        if (Mode == UpsMode.Battery && BatteryMinutesAtFullLoad > 0)
        {
            var loadFactor = Math.Max(0.05, LoadKw / RatedKw);
            var drainPct = (seconds / (BatteryMinutesAtFullLoad * 60.0)) * 100.0 * loadFactor;
            StateOfChargePct = Math.Max(0.0, StateOfChargePct - drainPct);
            if (StateOfChargePct <= 0.0)
            {
                Mode = UpsMode.Offline;
            }
        }
        else if (Mode == UpsMode.Online && StateOfChargePct < 100.0)
        {
            StateOfChargePct = Math.Min(100.0, StateOfChargePct + seconds * 0.05);
        }
    }
}
