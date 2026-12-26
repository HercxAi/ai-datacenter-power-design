using Hercx.PowerSim.Ai;
using Hercx.PowerSim.Domain;
using Hercx.PowerSim.Protocols;

namespace Hercx.PowerSim.Simulation;

public enum PlantScenario
{
    Normal,
    AiTrainingSpike,
    UtilityFeedALoss,
    TransformerT1Fault,
    CduPumpTrip
}

/// <summary>
/// End-to-end EPMS plant model: dual 230 kV utility, N+1 transformers, 4-to-make-3 MV,
/// 2N UPS, 36 gensets, and 20 MW / 40 MWh BESS.
/// </summary>
public sealed class PowerPlantSimulator
{
    public const double DesignItMw = 100.0;
    public const double DesignMechanicalMw = 14.5;
    public const double DesignHouseMw = 2.5;
    public const int GeneratorCount = 36;
    public const double GeneratorMw = 3.25;

    private readonly DemandForecaster _forecaster = new();
    private readonly PredictiveMaintenanceEngine _maintenance = new();
    private readonly List<double> _itHistory = [100.0, 100.0, 100.2, 99.8, 100.1];
    private double _rideThroughSeconds;

    public PowerPlantSimulator()
    {
        UtilityA = new Breaker("52-U-A", "52-HV", 230, 40, BreakerState.Closed);
        UtilityB = new Breaker("52-U-B", "52-HV", 230, 40, BreakerState.Closed);
        T1Primary = new Breaker("52-T1-P", "52-HV", 230, 40, BreakerState.Closed);
        T1Secondary = new Breaker("52-T1-S", "52-MV", 34.5, 40, BreakerState.Closed);
        T2Primary = new Breaker("52-T2-P", "52-HV", 230, 40, BreakerState.Closed);
        T2Secondary = new Breaker("52-T2-S", "52-MV", 34.5, 40, BreakerState.Closed);
        MvTie = new Breaker("52-MV-TIE", "52-MV", 34.5, 40, BreakerState.Closed);
        Ats = new Breaker("ATS-MV", "ATS", 34.5, 40, BreakerState.Closed);

        T1Relay = new ProtectiveRelay("87T-T1", "T1", instantaneousPickupA: 18000, timePickupA: 2500, differentialPickupPu: 0.30);
        FeederRelay = new ProtectiveRelay("51-MV-1", "MV-FDR-1", instantaneousPickupA: 12000, timePickupA: 1800);
        MvMeter = new PowerMeter("MM-MV-1", "BUS-MV-1");
        UpsA = new UpsSystem("UPS-A", ratedKw: 2500);
        UpsB = new UpsSystem("UPS-B", ratedKw: 2500);
        Bess = new BessSystem();
        Generators = Enumerable.Range(1, GeneratorCount)
            .Select(i => new Generator($"GEN-{i:00}"))
            .ToArray();

        ApplyScenario(PlantScenario.Normal);
    }

    public Breaker UtilityA { get; }
    public Breaker UtilityB { get; }
    public Breaker T1Primary { get; }
    public Breaker T1Secondary { get; }
    public Breaker T2Primary { get; }
    public Breaker T2Secondary { get; }
    public Breaker MvTie { get; }
    public Breaker Ats { get; }
    public ProtectiveRelay T1Relay { get; }
    public ProtectiveRelay FeederRelay { get; }
    public PowerMeter MvMeter { get; }
    public UpsSystem UpsA { get; }
    public UpsSystem UpsB { get; }
    public BessSystem Bess { get; }
    public Generator[] Generators { get; }
    public PlantScenario Scenario { get; private set; }
    public bool UtilityAAvailable { get; private set; } = true;
    public bool UtilityBAvailable { get; private set; } = true;
    public bool TransformerT1Healthy { get; private set; } = true;
    public bool CduPumpHealthy { get; private set; } = true;
    public double ItLoadMw { get; private set; } = DesignItMw;
    public double MechanicalLoadMw { get; private set; } = DesignMechanicalMw;
    public double HouseLoadMw { get; private set; } = DesignHouseMw;
    public Iec61850Stub Iec61850 { get; } = new();
    public ModbusTcpServerStub Modbus { get; } = new();
    public GooseTripMessage? LastGooseTrip { get; private set; }

    public double FacilityLoadMw => ItLoadMw + MechanicalLoadMw + HouseLoadMw;
    public double Pue => ItLoadMw <= 0 ? 0 : FacilityLoadMw / ItLoadMw;

    public void ApplyScenario(PlantScenario scenario)
    {
        ResetHealthyPlant();
        Scenario = scenario;

        switch (scenario)
        {
            case PlantScenario.Normal:
                ItLoadMw = DesignItMw;
                MechanicalLoadMw = DesignMechanicalMw;
                Bess.Dispatch(BessMode.Idle, 0);
                break;
            case PlantScenario.AiTrainingSpike:
                ItLoadMw = DesignItMw + 18.0;
                MechanicalLoadMw = DesignMechanicalMw + 2.4;
                _itHistory.AddRange([102, 106, 111, 118]);
                var forecast = _forecaster.Forecast(_itHistory);
                Bess.Dispatch(BessMode.RampSmoothing, forecast.BessDispatchTargetMw);
                break;
            case PlantScenario.UtilityFeedALoss:
                UtilityAAvailable = false;
                UtilityA.Open();
                ExecuteN1UtilityFailover();
                break;
            case PlantScenario.TransformerT1Fault:
                ExecuteTransformerT1Fault();
                break;
            case PlantScenario.CduPumpTrip:
                CduPumpHealthy = false;
                MechanicalLoadMw = DesignMechanicalMw - 0.8;
                break;
        }

        RefreshMeters();
    }

    public void Tick(double seconds)
    {
        foreach (var gen in Generators)
        {
            var share = Generators.Count(g => g.State == GeneratorState.Parallel);
            var dispatch = share == 0 ? 0 : Math.Min(GeneratorMw, FacilityLoadMw / Math.Max(share, 1));
            gen.Tick(seconds, dispatch);
        }

        Bess.Tick(seconds);
        UpsA.Tick(seconds);
        UpsB.Tick(seconds);

        if (Scenario == PlantScenario.UtilityFeedALoss)
        {
            _rideThroughSeconds += seconds;
            var started = Generators.Where(g => g.State is not (GeneratorState.Standby or GeneratorState.Cooldown)).ToArray();
            var gensetsReady = started.Length > 0 && started.All(g => g.State == GeneratorState.Parallel);
            if ((UtilityBAvailable && _rideThroughSeconds >= 3.0) || gensetsReady)
            {
                UpsA.TransferToOnline();
                UpsB.TransferToOnline();
            }
        }
    }

    public PlantTelemetry CaptureTelemetry()
    {
        var genMw = Generators.Sum(g => g.OutputMw);
        var utilA = UtilityAAvailable && TransformerT1Healthy && UtilityA.IsClosed ? FacilityLoadMw / 2.0 : 0.0;
        var utilB = UtilityBAvailable && UtilityB.IsClosed
            ? (UtilityAAvailable && TransformerT1Healthy ? FacilityLoadMw / 2.0 : FacilityLoadMw - Bess.DispatchMw)
            : 0.0;

        if (Scenario == PlantScenario.UtilityFeedALoss)
        {
            utilA = 0;
            utilB = UtilityBAvailable ? Math.Max(0, FacilityLoadMw - Bess.DispatchMw - genMw) : 0;
        }

        if (Scenario == PlantScenario.TransformerT1Fault)
        {
            utilA = 0;
            utilB = FacilityLoadMw;
        }

        var alerts = BuildAlerts();
        var buses = BuildBuses();
        var telemetry = new PlantTelemetry
        {
            Scenario = Scenario.ToString(),
            TimestampUtc = DateTimeOffset.UtcNow,
            ItLoadMw = ItLoadMw,
            MechanicalLoadMw = MechanicalLoadMw,
            FacilityLoadMw = FacilityLoadMw,
            Pue = Pue,
            UtilityAMw = utilA,
            UtilityBMw = Math.Max(0, utilB),
            BessMw = Bess.DispatchMw,
            GeneratorMw = genMw,
            RedundancyStatus = DescribeRedundancy(),
            Buses = buses,
            Alerts = alerts,
            DeviceStates = new Dictionary<string, string>
            {
                ["52-U-A"] = UtilityA.State.ToString(),
                ["52-U-B"] = UtilityB.State.ToString(),
                ["52-T1-S"] = T1Secondary.State.ToString(),
                ["52-T2-S"] = T2Secondary.State.ToString(),
                ["UPS-A"] = UpsA.Mode.ToString(),
                ["UPS-B"] = UpsB.Mode.ToString(),
                ["BESS"] = Bess.Mode.ToString(),
                ["GEN-01"] = Generators[0].State.ToString(),
                ["ATS-MV"] = Ats.State.ToString()
            }
        };

        Modbus.MapTelemetry(telemetry, UpsA.StateOfChargePct);
        return telemetry;
    }

    public DemandForecast ForecastDemand() => _forecaster.Forecast(_itHistory);

    private void ResetHealthyPlant()
    {
        UtilityAAvailable = true;
        UtilityBAvailable = true;
        TransformerT1Healthy = true;
        CduPumpHealthy = true;
        ItLoadMw = DesignItMw;
        MechanicalLoadMw = DesignMechanicalMw;
        HouseLoadMw = DesignHouseMw;
        LastGooseTrip = null;
        _rideThroughSeconds = 0;

        foreach (var brk in new[] { UtilityA, UtilityB, T1Primary, T1Secondary, T2Primary, T2Secondary, MvTie, Ats })
        {
            if (brk.State is BreakerState.Tripped or BreakerState.Lockout)
            {
                brk.Reset();
            }

            if (brk.State == BreakerState.RackedOut)
            {
                brk.RackIn();
            }

            brk.Close();
        }

        UpsA.TransferToOnline();
        UpsB.TransferToOnline();
        UpsA.SetLoad(1250);
        UpsB.SetLoad(1250);
        Bess.Dispatch(BessMode.Idle, 0);

        foreach (var gen in Generators)
        {
            if (gen.State != GeneratorState.Standby)
            {
                gen.Stop();
                gen.Stop();
            }
        }
    }

    private void ExecuteN1UtilityFailover()
    {
        // ATS prefers remaining utility; BESS bridges the AI bus until gensets parallel if Feed B is also weak.
        Ats.Open();
        Ats.Close();
        UpsA.TransferToBattery();
        UpsB.TransferToBattery();
        Bess.Dispatch(BessMode.RampSmoothing, 18.0);

        if (!UtilityBAvailable)
        {
            foreach (var gen in Generators)
            {
                gen.Start();
            }
        }
        else
        {
            // Keep a spinning reserve of 8 gensets for ride-through drills; utility B carries the plant.
            for (var i = 0; i < 8; i++)
            {
                Generators[i].Start();
            }
        }
    }

    private void ExecuteTransformerT1Fault()
    {
        TransformerT1Healthy = false;
        var trip = T1Relay.Evaluate(phaseCurrentA: 900, voltagePu: 0.99, differentialPu: 0.62);
        if (trip is not null)
        {
            T1Primary.Trip(trip.Reason);
            T1Secondary.Trip(trip.Reason);
            T1Primary.Lockout("86-T1 lockout after 87T");
            T1Secondary.Lockout("86-T1 lockout after 87T");
            LastGooseTrip = Iec61850.CreateGooseTrip(T1Secondary.Id, trip.Reason);
        }

        Bess.Dispatch(BessMode.PeakShaving, 8.0);
    }

    private void RefreshMeters()
    {
        var mvKv = 34.5 * MvVoltagePu();
        MvMeter.Measure(FacilityLoadMw * 1000.0 / 4.0, 0.96, mvKv * 1000.0, thdPct: Scenario == PlantScenario.AiTrainingSpike ? 6.8 : 4.2);
        UpsA.SetLoad(ItLoadMw * 1000.0 / 80.0);
        UpsB.SetLoad(ItLoadMw * 1000.0 / 80.0);
    }

    private double MvVoltagePu()
    {
        return Scenario switch
        {
            PlantScenario.AiTrainingSpike => 0.978,
            PlantScenario.UtilityFeedALoss => 0.985,
            PlantScenario.TransformerT1Fault => 0.981,
            PlantScenario.CduPumpTrip => 1.004,
            _ => 0.996
        };
    }

    private IReadOnlyList<BusTelemetry> BuildBuses()
    {
        var mvPu = MvVoltagePu();
        var lvPu = mvPu - 0.008;
        var loading = Scenario == PlantScenario.TransformerT1Fault ? 92.0 : Scenario == PlantScenario.AiTrainingSpike ? 88.0 : 47.0;
        return
        [
            Bus("BUS-UTIL-A", 230, UtilityAAvailable ? 1.020 : 0.0, UtilityAAvailable ? 48 : 0),
            Bus("BUS-UTIL-B", 230, UtilityBAvailable ? 1.018 : 0.0, Scenario == PlantScenario.TransformerT1Fault || Scenario == PlantScenario.UtilityFeedALoss ? 94 : 48),
            Bus("BUS-MV-1", 34.5, mvPu, loading),
            Bus("BUS-MV-2", 34.5, mvPu - 0.002, loading - 1),
            Bus("BUS-MV-3", 34.5, mvPu - 0.001, loading),
            Bus("BUS-MV-4", 34.5, mvPu - 0.003, loading - 2),
            Bus("BUS-LV-IT", 0.415, lvPu, Scenario == PlantScenario.AiTrainingSpike ? 91 : 78),
            Bus("BUS-LV-MECH", 0.480, lvPu + 0.002, CduPumpHealthy ? 72 : 61),
            Bus("BUS-48VDC", 0.048, 0.992, Scenario == PlantScenario.AiTrainingSpike ? 93 : 80)
        ];
    }

    private static BusTelemetry Bus(string id, double kv, double pu, double loading) => new()
    {
        Id = id,
        NominalKv = kv,
        VoltagePu = pu,
        VoltagePct = pu * 100.0,
        LoadingPct = loading
    };

    private List<string> BuildAlerts()
    {
        var alerts = new List<string>();
        var xfmr = _maintenance.EvaluateTransformers(
        [
            new TransformerHealthSample
            {
                AssetId = "T1",
                HotSpotC = Scenario == PlantScenario.AiTrainingSpike ? 112.4 : Scenario == PlantScenario.TransformerT1Fault ? 128.0 : 86.0,
                HydrogenPpm = Scenario == PlantScenario.TransformerT1Fault ? 180 : 42,
                AcetylenePpm = Scenario == PlantScenario.TransformerT1Fault ? 3.4 : 0.1,
                LoadPct = Scenario == PlantScenario.TransformerT1Fault ? 0 : Scenario == PlantScenario.AiTrainingSpike ? 71 : 47
            },
            new TransformerHealthSample
            {
                AssetId = "T2",
                HotSpotC = Scenario is PlantScenario.TransformerT1Fault or PlantScenario.UtilityFeedALoss ? 108.5 : 84.0,
                HydrogenPpm = 38,
                AcetylenePpm = 0.0,
                LoadPct = Scenario is PlantScenario.TransformerT1Fault or PlantScenario.UtilityFeedALoss ? 94 : 47
            }
        ]);
        alerts.AddRange(xfmr.Select(a => $"{a.Severity}: {a.AssetId} {a.Message}"));

        var ups = _maintenance.EvaluateUps(
        [
            new UpsHealthSample { AssetId = "UPS-A", CapacitorHealthPct = UpsA.CapacitorHealthPct, LoadPct = UpsA.LoadPct, BatterySocPct = UpsA.StateOfChargePct },
            new UpsHealthSample { AssetId = "UPS-B", CapacitorHealthPct = 82.0, LoadPct = UpsB.LoadPct, BatterySocPct = UpsB.StateOfChargePct }
        ]);
        alerts.AddRange(ups.Select(a => $"{a.Severity}: {a.AssetId} {a.Message}"));

        if (!CduPumpHealthy)
        {
            alerts.Add("Critical: CDU-P1 pump trip — N+1 pump CDU-P2 carrying the liquid loop.");
        }

        if (Scenario == PlantScenario.AiTrainingSpike)
        {
            alerts.Add(_forecaster.Forecast(_itHistory).Narrative);
        }

        if (LastGooseTrip is not null)
        {
            alerts.Add($"GOOSE trip published for {LastGooseTrip.BreakerId}: {LastGooseTrip.Reason}");
        }

        return alerts;
    }

    private string DescribeRedundancy()
    {
        return Scenario switch
        {
            PlantScenario.UtilityFeedALoss => "N-1: Utility A lost; ATS aligned to Feed B; BESS bridging; gensets starting.",
            PlantScenario.TransformerT1Fault => "N-1: T1 locked out on 87T; T2 carrying the 34.5 kV plant (N+1 intact).",
            PlantScenario.CduPumpTrip => "N+1 cooling: CDU pump P1 tripped; P2 online; IT bus remains 2N.",
            PlantScenario.AiTrainingSpike => "Distributed redundant MV within 4-to-make-3 limits; BESS smoothing +18 MW IT ramp.",
            _ => "N+1 transformers, 4-to-make-3 MV, 2N UPS, dual 230 kV utility — all healthy."
        };
    }
}
