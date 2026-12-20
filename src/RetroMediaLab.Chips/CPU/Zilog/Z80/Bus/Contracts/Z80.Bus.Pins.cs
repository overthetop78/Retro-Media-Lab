using Z80PinEncoding = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80PinEncoding;
using Z80BusLines = RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Constants.Z80BusLines;

namespace RetroMediaLab.Chips.CPU.Zilog.Z80.Bus.Contracts;

/// <summary>Snapshot immuable des sorties ; null signifie haute impédance.
/// Niveaux et pilotage partagent un mot, sans construire six Nullable par notification.</summary>
public readonly record struct Z80BusPins
{
    private readonly ulong _bits;
    internal ulong EncodedLevels => _bits;
    internal Z80BusPins(ulong bits) => _bits = bits;

    public Z80BusPins(ushort? Address, byte? Data, bool? MemoryRequestHigh, bool? IoRequestHigh,
        bool? ReadHigh, bool? WriteHigh, bool MachineCycleOneHigh, bool RefreshHigh,
        bool HaltHigh = true, bool BusAcknowledgeHigh = true)
    {
        this = default;
        this.Address = Address; this.Data = Data;
        this.MemoryRequestHigh = MemoryRequestHigh; this.IoRequestHigh = IoRequestHigh;
        this.ReadHigh = ReadHigh; this.WriteHigh = WriteHigh;
        this.MachineCycleOneHigh = MachineCycleOneHigh; this.RefreshHigh = RefreshHigh;
        this.HaltHigh = HaltHigh; this.BusAcknowledgeHigh = BusAcknowledgeHigh;
    }

    public ushort? Address
    {
        get => (_bits & Z80PinEncoding.AddressDriven) == 0 ? null : (ushort)_bits;
        init => _bits = WithEncodedOutput(Z80BusLines.Address, value.HasValue ? value.Value : -1)._bits;
    }
    public byte? Data
    {
        get => (_bits & Z80PinEncoding.DataDriven) == 0 ? null : (byte)(_bits >> Z80PinEncoding.DataShift);
        init => _bits = WithEncodedOutput(Z80BusLines.Data, value.HasValue ? value.Value : -1)._bits;
    }
    public bool? MemoryRequestHigh
    {
        get => (_bits & Z80PinEncoding.MemoryDriven) == 0 ? null : (_bits & Z80PinEncoding.MemoryHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.Memory, value.HasValue ? value.Value ? 1 : 0 : -1)._bits;
    }
    public bool? IoRequestHigh
    {
        get => (_bits & Z80PinEncoding.IoDriven) == 0 ? null : (_bits & Z80PinEncoding.IoHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.Io, value.HasValue ? value.Value ? 1 : 0 : -1)._bits;
    }
    public bool? ReadHigh
    {
        get => (_bits & Z80PinEncoding.ReadDriven) == 0 ? null : (_bits & Z80PinEncoding.ReadHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.Read, value.HasValue ? value.Value ? 1 : 0 : -1)._bits;
    }
    public bool? WriteHigh
    {
        get => (_bits & Z80PinEncoding.WriteDriven) == 0 ? null : (_bits & Z80PinEncoding.WriteHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.Write, value.HasValue ? value.Value ? 1 : 0 : -1)._bits;
    }
    public bool MachineCycleOneHigh
    {
        get => (_bits & Z80PinEncoding.M1High) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.M1, value ? 1 : 0)._bits;
    }
    public bool RefreshHigh
    {
        get => (_bits & Z80PinEncoding.RefreshHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.Refresh, value ? 1 : 0)._bits;
    }
    public bool HaltHigh
    {
        get => (_bits & Z80PinEncoding.HaltHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.Halt, value ? 1 : 0)._bits;
    }
    public bool BusAcknowledgeHigh
    {
        get => (_bits & Z80PinEncoding.BusAckHigh) != 0;
        init => _bits = WithEncodedOutput(Z80BusLines.BusAcknowledge, value ? 1 : 0)._bits;
    }

    // Même qualification que les niveaux typés, directement sur les fils reçus.
    public bool IsMemoryRead() => (_bits & (Z80PinEncoding.MemoryRead | Z80PinEncoding.MemoryHigh | Z80PinEncoding.ReadHigh)) == Z80PinEncoding.MemoryRead;
    public bool IsIoRead() => (_bits & (Z80PinEncoding.IoRead | Z80PinEncoding.IoHigh | Z80PinEncoding.ReadHigh)) == Z80PinEncoding.IoRead;
    public bool IsMemoryWrite() => (_bits & (Z80PinEncoding.MemoryWrite | Z80PinEncoding.MemoryHigh | Z80PinEncoding.WriteHigh)) == Z80PinEncoding.MemoryWrite;
    public bool IsIoWrite() => (_bits & (Z80PinEncoding.IoWrite | Z80PinEncoding.IoHigh | Z80PinEncoding.WriteHigh)) == Z80PinEncoding.IoWrite;
    public ushort GetAddressOrZero() => (ushort)_bits;
    public byte GetDataOrZero() => (byte)(_bits >> Z80PinEncoding.DataShift);
    /// <summary>Physical drive masks for address/data, without constructing nullable bus values.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool AddressDriven => (_bits & Z80PinEncoding.AddressDriven) != 0;
    [System.Text.Json.Serialization.JsonIgnore]
    public bool DataDriven => (_bits & Z80PinEncoding.DataDriven) != 0;
    /// <summary>MREQ, IORQ, RD, WR in bits 0..3; remaining bits are M1, RFSH, HALT, BUSACK.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public byte ControlLevels => (byte)(_bits >> 24);
    /// <summary>Drive qualification for the first four ControlLevels bits.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public byte ControlDriven => (byte)((_bits >> 34) & 15);
    public bool Equals(Z80BusPins other) => _bits == other._bits;
    public override int GetHashCode() => _bits.GetHashCode();

    internal int GetEncodedOutput(int line)
    {
        if (line == Z80BusLines.Address) return (_bits & Z80PinEncoding.AddressDriven) == 0 ? -1 : (ushort)_bits;
        if (line == Z80BusLines.Data) return (_bits & Z80PinEncoding.DataDriven) == 0 ? -1 : (byte)(_bits >> Z80PinEncoding.DataShift);
        return line < Z80BusLines.M1 && (_bits & (1UL << (line + Z80PinEncoding.DrivenShift))) == 0
            ? -1 : (int)((_bits >> (line + Z80PinEncoding.ControlShift)) & 1);
    }

    internal Z80BusPins WithEncodedOutput(int line, int target)
    {
        ulong mask, value;
        if (line == Z80BusLines.Address)
        {
            mask = Z80PinEncoding.AddressMask | Z80PinEncoding.AddressDriven;
            value = target < 0 ? 0 : (ulong)(ushort)target | Z80PinEncoding.AddressDriven;
        }
        else if (line == Z80BusLines.Data)
        {
            mask = Z80PinEncoding.DataMask | Z80PinEncoding.DataDriven;
            value = target < 0 ? 0 : ((ulong)(byte)target << Z80PinEncoding.DataShift) | Z80PinEncoding.DataDriven;
        }
        else
        {
            mask = 1UL << (line + Z80PinEncoding.ControlShift);
            value = target > 0 ? mask : 0;
            if (line < Z80BusLines.M1)
            {
                ulong driven = 1UL << (line + Z80PinEncoding.DrivenShift);
                mask |= driven;
                if (target >= 0) value |= driven;
            }
        }
        return new((_bits & ~mask) | value);
    }

    public void Deconstruct(out ushort? Address, out byte? Data, out bool? MemoryRequestHigh,
        out bool? IoRequestHigh, out bool? ReadHigh, out bool? WriteHigh, out bool MachineCycleOneHigh,
        out bool RefreshHigh, out bool HaltHigh, out bool BusAcknowledgeHigh)
    {
        Address = this.Address; Data = this.Data; MemoryRequestHigh = this.MemoryRequestHigh;
        IoRequestHigh = this.IoRequestHigh; ReadHigh = this.ReadHigh; WriteHigh = this.WriteHigh;
        MachineCycleOneHigh = this.MachineCycleOneHigh; RefreshHigh = this.RefreshHigh;
        HaltHigh = this.HaltHigh; BusAcknowledgeHigh = this.BusAcknowledgeHigh;
    }
}
