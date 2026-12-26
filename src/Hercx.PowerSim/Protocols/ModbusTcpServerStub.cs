using System.Buffers.Binary;
using Hercx.PowerSim.Domain;

namespace Hercx.PowerSim.Protocols;

/// <summary>
/// Minimal Modbus TCP holding-register map and MBAP encoder for EPMS integration stubs.
/// Register map (0-based PDU addresses):
/// 0  Facility kW / 10
/// 1  IT kW / 10
/// 2  Mechanical kW / 10
/// 3  PUE * 1000
/// 4  Utility A kW / 10
/// 5  Utility B kW / 10
/// 6  BESS kW / 10 (signed as two's complement)
/// 7  Generator kW / 10
/// 8  MV bus 1 voltage * 10 (percent)
/// 9  UPS SoC percent * 10
/// </summary>
public sealed class ModbusTcpServerStub
{
    public const ushort ProtocolId = 0;
    public const byte FunctionReadHoldingRegisters = 0x03;
    public const int RegisterCount = 16;

    private readonly ushort[] _holding = new ushort[RegisterCount];

    public IReadOnlyList<ushort> HoldingRegisters => _holding;

    public void MapTelemetry(PlantTelemetry telemetry, double upsSocPct = 100.0)
    {
        _holding[0] = Scale(telemetry.FacilityLoadMw * 1000.0, 0.1);
        _holding[1] = Scale(telemetry.ItLoadMw * 1000.0, 0.1);
        _holding[2] = Scale(telemetry.MechanicalLoadMw * 1000.0, 0.1);
        _holding[3] = Scale(telemetry.Pue, 0.001);
        _holding[4] = Scale(telemetry.UtilityAMw * 1000.0, 0.1);
        _holding[5] = Scale(telemetry.UtilityBMw * 1000.0, 0.1);
        _holding[6] = unchecked((ushort)(short)Math.Round(telemetry.BessMw * 1000.0 / 0.1));
        _holding[7] = Scale(telemetry.GeneratorMw * 1000.0, 0.1);

        var mv = telemetry.Buses.FirstOrDefault(b => b.Id == "BUS-MV-1");
        _holding[8] = Scale(mv?.VoltagePct ?? 100.0, 0.1);
        _holding[9] = Scale(upsSocPct, 0.1);
    }

    public ushort ReadHolding(int address)
    {
        if (address < 0 || address >= _holding.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(address));
        }

        return _holding[address];
    }

    public byte[] EncodeReadHoldingResponse(ushort transactionId, byte unitId, ushort startAddress, ushort quantity)
    {
        if (quantity == 0 || startAddress + quantity > _holding.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        var byteCount = quantity * 2;
        var pduLength = 3 + byteCount; // unit + function + byte count + data, length field excludes transaction/protocol/length
        var frame = new byte[9 + byteCount];
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(0, 2), transactionId);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(2, 2), ProtocolId);
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(4, 2), (ushort)pduLength);
        frame[6] = unitId;
        frame[7] = FunctionReadHoldingRegisters;
        frame[8] = (byte)byteCount;
        for (var i = 0; i < quantity; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(9 + (i * 2), 2), _holding[startAddress + i]);
        }

        return frame;
    }

    public static ushort Scale(double engineeringValue, double registerLsb)
    {
        var raw = Math.Round(engineeringValue / registerLsb);
        return (ushort)Math.Clamp(raw, 0, ushort.MaxValue);
    }
}
