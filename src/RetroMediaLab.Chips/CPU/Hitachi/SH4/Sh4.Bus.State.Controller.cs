using System;
using System.Diagnostics;
using System.Numerics;

namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

internal sealed partial class Sh4BusStateController
{
    internal Sh4BusStateController(Sh4Platform platform) => _platform = platform;

    internal uint PortAData { set => SetValue(Pdtra, value); }
    internal uint PortAControl { set => SetValue(Pctra, value); }

    private uint GetValue(uint offset) => Registers[offset / sizeof(uint)];
    private void SetValue(uint offset, uint value) => Registers[offset / sizeof(uint)] = value;

    internal uint Read(uint address, int size)
    {
        uint offset = address & AddressMask;
        if ((address & AlignmentMask) == 0)
        {
            switch (offset)
            {
                case Bcr1 or Wcr1 or Wcr2 or Wcr3 or Mcr or Pctra or Pctrb
                    when size == sizeof(uint): return GetValue(offset);
                case Bcr2 or Pcr or Rtcsr or Rtcnt or Rtcor or Rfcr or Pdtrb or Gpioic
                    when size == sizeof(ushort): return (ushort)GetValue(offset);
                case Pdtra when size == sizeof(ushort):
                    return _arcadePort ? _platform.ReadBoardId() : ReadPortA();
            }
        }
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
            ValidateSize(size);
        Trace.TraceInformation(InvalidRead, nameof(Sh4BusStateController), nameof(Read), size, address);
        return 0;
    }

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint offset = address & AddressMask;
        uint value = uint.CreateTruncating(data);
        if ((address & AlignmentMask) == 0)
        {
            switch (offset)
            {
                case Bcr1 when size == sizeof(uint): SetValue(offset, value & Bcr1Mask); return;
                case Bcr2 when size == sizeof(ushort): SetValue(offset, value & Bcr2Mask); return;
                case Wcr1 when size == sizeof(uint): SetValue(offset, value & Wcr1Mask); return;
                case Wcr2 when size == sizeof(uint): SetValue(offset, value & Wcr2Mask); return;
                case Wcr3 when size == sizeof(uint): SetValue(offset, value & Wcr3Mask); return;
                case Mcr when size == sizeof(uint): SetValue(offset, value & McrMask); return;
                case Pcr or Gpioic when size == sizeof(ushort): SetValue(offset, (ushort)value); return;
                case Rtcsr or Rtcnt or Rtcor when size == sizeof(ushort): SetValue(offset, (byte)value); return;
                case Pctra when size == sizeof(uint): SetValue(offset, value); return;
                case Pdtra when size == sizeof(ushort):
                    SetValue(offset, (ushort)value);
                    if (_arcadePort) _platform.WriteBoardId((ushort)value);
                    return;
                case Pctrb when size == sizeof(uint): SetValue(offset, (byte)value); return;
                case Pdtrb when size == sizeof(ushort): SetValue(offset, value & PortBDataMask); return;
            }
        }
        if ((address & AlignmentMask) == 0 && offset < RegisterCount * sizeof(uint))
            ValidateSize(size);
        Trace.TraceInformation(InvalidWrite, nameof(Sh4BusStateController), nameof(Write), size, address, value);
    }

    private ushort ReadPortA()
    {
        uint control = GetValue(Pctra) & PortLowMask;
        uint data = GetValue(Pdtra) & PortLowMask;
        ushort result = control switch
        {
            PortAlwaysHigh => PortHighResult,
            PortHighUnlessData when data != PortSelectedData => PortHighResult,
            PortHighIfData when data == PortSelectedData => PortHighResult,
            _ => 0
        };
        return (ushort)(result | (_platform.Cable << CableShift));
    }

    internal void Initialize() => Reset();

    internal void Reset()
    {
        Array.Clear(Registers);
        SetValue(Bcr2, Bcr2Reset);
        SetValue(Wcr1, Wcr1Mask);
        SetValue(Wcr2, Wcr2Mask);
        SetValue(Wcr3, Wcr3Mask);
        SetValue(Rfcr, RefreshReset);
        _arcadePort = _platform.IsNaomi || _platform.IsSystemSp;
    }

    internal void Terminate() { }

    private static void ValidateSize(int size)
    {
        if (size is not (sizeof(byte) or sizeof(ushort) or sizeof(uint)))
            throw new ArgumentOutOfRangeException(nameof(size), size, null);
    }
}
