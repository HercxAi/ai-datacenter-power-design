using System.Text;
using Hercx.PowerSim.Domain;

namespace Hercx.PowerSim.Protocols;

public sealed class LogicalNode
{
    public required string Name { get; init; }
    public required string LnClass { get; init; }
    public required IReadOnlyDictionary<string, string> DataObjects { get; init; }
}

public sealed class GooseTripMessage
{
    public required string GoCbRef { get; init; }
    public required string GoId { get; init; }
    public required string DataSet { get; init; }
    public required uint StNum { get; init; }
    public required uint SqNum { get; init; }
    public required bool Trip { get; init; }
    public required string BreakerId { get; init; }
    public required string Reason { get; init; }
}

/// <summary>
/// IEC 61850 logical-node and GOOSE trip stub for XCBR / MMXU / PTOC integration.
/// Encoding is a deterministic UTF-8 GOOSE payload suitable for unit tests, not a full ASN.1 stack.
/// </summary>
public sealed class Iec61850Stub
{
    private uint _stNum = 1;
    private uint _sqNum;

    public LogicalNode CreateXcbr(Breaker breaker)
    {
        return new LogicalNode
        {
            Name = $"{breaker.Id}/XCBR1",
            LnClass = "XCBR",
            DataObjects = new Dictionary<string, string>
            {
                ["Pos.stVal"] = breaker.IsClosed ? "closed" : "open",
                ["BlkOpn.stVal"] = breaker.IsLockout ? "true" : "false",
                ["CBOpCap.stVal"] = breaker.State == BreakerState.RackedOut ? "none" : "open-close"
            }
        };
    }

    public LogicalNode CreateMmxu(PowerMeter meter)
    {
        var r = meter.LastReading;
        return new LogicalNode
        {
            Name = $"{meter.Id}/MMXU1",
            LnClass = "MMXU",
            DataObjects = new Dictionary<string, string>
            {
                ["TotW.mag"] = r.Kilowatts.ToString("F1"),
                ["TotVAr.mag"] = r.Kilovars.ToString("F1"),
                ["TotVA.mag"] = r.KilovoltAmperes.ToString("F1"),
                ["TotPF.mag"] = r.PowerFactor.ToString("F3"),
                ["PPV.phsAB.cVal"] = r.VoltageLl.ToString("F1"),
                ["A.phsA.cVal"] = r.CurrentPhaseA.ToString("F1"),
                ["Hz.mag"] = r.FrequencyHz.ToString("F2")
            }
        };
    }

    public LogicalNode CreatePtoc(ProtectiveRelay relay)
    {
        return new LogicalNode
        {
            Name = $"{relay.Id}/PTOC1",
            LnClass = "PTOC",
            DataObjects = new Dictionary<string, string>
            {
                ["Op.general"] = relay.LastTrip is null ? "false" : "true",
                ["Str.general"] = relay.TimeOvercurrentArmed ? "true" : "false",
                ["Op.reason"] = relay.LastTrip?.AnsiCode ?? "none"
            }
        };
    }

    public GooseTripMessage CreateGooseTrip(string breakerId, string reason, bool trip = true)
    {
        _stNum++;
        _sqNum = 0;
        return new GooseTripMessage
        {
            GoCbRef = "HERCXLD0/LLN0$GO$gcbTrip",
            GoId = "HERCX_GOOSE_TRIP",
            DataSet = "HERCXLD0/LLN0$dsTrip",
            StNum = _stNum,
            SqNum = _sqNum,
            Trip = trip,
            BreakerId = breakerId,
            Reason = reason
        };
    }

    public byte[] EncodeGoose(GooseTripMessage message)
    {
        var payload =
            $"GOOSE|{message.GoCbRef}|{message.GoId}|{message.DataSet}|st={message.StNum}|sq={message.SqNum}|trip={(message.Trip ? 1 : 0)}|brk={message.BreakerId}|why={message.Reason}";
        return Encoding.UTF8.GetBytes(payload);
    }

    public GooseTripMessage DecodeGoose(byte[] payload)
    {
        var text = Encoding.UTF8.GetString(payload);
        var parts = text.Split('|');
        if (parts.Length < 9 || parts[0] != "GOOSE")
        {
            throw new InvalidOperationException("Invalid GOOSE stub payload.");
        }

        return new GooseTripMessage
        {
            GoCbRef = parts[1],
            GoId = parts[2],
            DataSet = parts[3],
            StNum = uint.Parse(parts[4].Split('=')[1]),
            SqNum = uint.Parse(parts[5].Split('=')[1]),
            Trip = parts[6].Split('=')[1] == "1",
            BreakerId = parts[7].Split('=')[1],
            Reason = parts[8].Split('=', 2)[1]
        };
    }
}
