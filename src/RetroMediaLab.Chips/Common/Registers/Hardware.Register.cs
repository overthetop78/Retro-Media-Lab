using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Common.Registers;

internal class HardwareRegister
{
    private Func<uint, byte> _read8;
    private Action<uint, byte> _write8;
    private Func<uint, ushort> _read16;
    private Action<uint, ushort> _write16;
    private Func<uint, uint> _read32;
    private Action<uint, uint> _write32;

    internal HardwareRegister()
    {
        _read8 = InvalidRead<byte>;
        _read16 = InvalidRead<ushort>;
        _read32 = InvalidRead<uint>;
        _write8 = InvalidWrite<byte>;
        _write16 = InvalidWrite<ushort>;
        _write32 = InvalidWrite<uint>;
    }

    internal T Read<T>(uint address) where T : unmanaged, IBinaryInteger<T> =>
        T.CreateTruncating(Read(address, Unsafe.SizeOf<T>()));

    internal uint Read(uint address, int size)
    {
        switch (size)
        {
            case 1:
                return _read8(address);
            case 2:
                return _read16(address);
            case 4:
                return _read32(address);
            default:
                throw new ArgumentOutOfRangeException(nameof(size), "invalid type size");
        }
    }

    internal void Write<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T> =>
        Write(address, Unsafe.SizeOf<T>(), uint.CreateTruncating(data));

    internal void Write(uint address, int size, uint data)
    {
        switch (size)
        {
            case 1:
                _write8(address, unchecked((byte)data));
                break;
            case 2:
                _write16(address, unchecked((ushort)data));
                break;
            case 4:
                _write32(address, data);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(size), "invalid type size");
        }
    }

    internal void SetReadHandler<T>(Func<uint, T> readHandler) where T : unmanaged, IBinaryInteger<T> =>
        SetReadHandler(Unsafe.SizeOf<T>(), address => uint.CreateTruncating(readHandler(address)));

    internal void SetReadHandler(int size, Func<uint, uint> readHandler)
    {
        switch (size)
        {
            case 1:
                _read8 = address => unchecked((byte)readHandler(address));
                break;
            case 2:
                _read16 = address => unchecked((ushort)readHandler(address));
                break;
            case 4:
                _read32 = readHandler;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(size), "invalid type size");
        }
    }

    internal void SetWriteHandler<T>(Action<uint, T> writeHandler) where T : unmanaged, IBinaryInteger<T> =>
        SetWriteHandler(Unsafe.SizeOf<T>(), (address, value) => writeHandler(address, T.CreateTruncating(value)));

    internal void SetWriteHandler(int size, Action<uint, uint> writeHandler)
    {
        switch (size)
        {
            case 1:
                _write8 = (address, value) => writeHandler(address, value);
                break;
            case 2:
                _write16 = (address, value) => writeHandler(address, value);
                break;
            case 4:
                _write32 = writeHandler;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(size), "invalid type size");
        }
    }

    private static T InvalidRead<T>(uint address) where T : unmanaged, IBinaryInteger<T>
    {
        Trace.TraceInformation($"Invalid register read<{Unsafe.SizeOf<T>()}> {address:x}");
        return T.Zero;
    }

    private static void InvalidWrite<T>(uint address, T value) where T : unmanaged, IBinaryInteger<T>
    {
        Trace.TraceInformation($"Invalid register write<{Unsafe.SizeOf<T>()}> {address:x} = {int.CreateTruncating(value):x}");
    }
}
