using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Common.Registers;

internal class RegisterBank
{
    private readonly ModuleRegister[] _registers;
    private readonly uint _addressMask;
    private readonly uint _baseAddress;

    internal uint[] Registers { get; }

    protected RegisterBank(int size, uint addressMask = 0xff, uint baseAddress = 0, bool pinned = false)
    {
        uint lastOffset = unchecked((uint)(size - 1) * sizeof(uint));
        if ((lastOffset & addressMask) != lastOffset)
            throw new ArgumentException("Size too big for address mask", nameof(size));

        _addressMask = addressMask;
        _baseAddress = baseAddress;
        Registers = pinned ? GC.AllocateArray<uint>(size, pinned: true) : new uint[size];
        _registers = new ModuleRegister[size];
        for (int index = 0; index < _registers.Length; index++)
            _registers[index] = new ModuleRegister(Registers, _addressMask, _baseAddress);
    }

    internal virtual void Initialize()
    {
        for (int index = 0; index < _registers.Length; index++)
            _registers[index] = new ModuleRegister(Registers, _addressMask, _baseAddress);
    }

    internal virtual void Reset() => Array.Clear(Registers);

    internal virtual void Terminate()
    {
    }

    internal ModuleRegister GetRegister(uint address)
    {
        uint index = (unchecked(address - _baseAddress) & _addressMask) / sizeof(uint);
        if (index >= _registers.Length)
            throw new ArgumentOutOfRangeException(nameof(address), "Out of bound register");

        return _registers[index];
    }

    internal void SetReadWrite(uint address, int size, uint mask = uint.MaxValue, uint orMask = 0) =>
        GetRegister(address).SetReadWrite(address, size, mask, orMask);

    internal void SetHandlers<T>(uint address, Func<uint, T> readHandler, Action<uint, T> writeHandler)
        where T : unmanaged, IBinaryInteger<T>
    {
        ModuleRegister register = GetRegister(address);
        register.SetReadHandler(readHandler);
        register.SetWriteHandler(writeHandler);
    }

    internal void SetHandlers16(uint address, Func<uint, ushort> read, Action<uint, ushort> write) =>
        SetHandlers(address, read, write);

    internal void SetHandlers32(uint address, Func<uint, uint> read, Action<uint, uint> write) =>
        SetHandlers(address, read, write);

    internal void SetWriteHandler<T>(uint address, Action<uint, T> writeHandler) where T : unmanaged, IBinaryInteger<T>
    {
        ModuleRegister register = GetRegister(address);
        register.SetReadOnly(address, Unsafe.SizeOf<T>());
        register.SetWriteHandler(writeHandler);
    }

    internal void SetWriteHandler8(uint address, Action<uint, byte> write) => SetWriteHandler(address, write);

    internal void SetWriteHandler16(uint address, Action<uint, ushort> write) => SetWriteHandler(address, write);

    internal void SetWriteHandler32(uint address, Action<uint, uint> write) => SetWriteHandler(address, write);

    internal void SetWriteOnly<T>(uint address, Action<uint, T>? writeHandler = null,
        uint mask = uint.MaxValue, uint orMask = 0) where T : unmanaged, IBinaryInteger<T>
    {
        ModuleRegister register = GetRegister(address);
        if (writeHandler is not null)
            register.SetWriteHandler(writeHandler);
        else
            register.SetWriteOnly(address, Unsafe.SizeOf<T>(), mask, orMask);
    }

    internal void SetWriteOnly8(uint address, Action<uint, byte>? write = null, uint mask = uint.MaxValue, uint orMask = 0) =>
        SetWriteOnly(address, write, mask, orMask);

    internal void SetReadOnly<T>(uint address, Func<uint, T>? readHandler = null) where T : unmanaged, IBinaryInteger<T>
    {
        ModuleRegister register = GetRegister(address);
        if (readHandler is not null)
            register.SetReadHandler(readHandler);
        else
            register.SetReadOnly(address, Unsafe.SizeOf<T>());
    }

    internal void SetReadOnly(uint address, int size, Func<uint, uint>? read = null)
    {
        ModuleRegister register = GetRegister(address);
        if (read is not null)
            register.SetReadHandler(size, read);
        else
            register.SetReadOnly(address, size);
    }

    internal void SetReadOnly8(uint address, Func<uint, byte> read) => SetReadOnly(address, read);

    internal void SetReadOnly16(uint address, Func<uint, ushort> read) => SetReadOnly(address, read);

    internal void SetReadOnly32(uint address, Func<uint, uint> read) => SetReadOnly(address, read);

    internal uint GetRegisterIndex(uint address) => (unchecked(address - _baseAddress) & _addressMask) / sizeof(uint);

    protected uint GetValue(uint address) => Registers[GetRegisterIndex(address)];

    protected void SetValue(uint address, uint value) => Registers[GetRegisterIndex(address)] = value;

    internal T Read<T>(uint address) where T : unmanaged, IBinaryInteger<T> =>
        T.CreateTruncating(Read(address, Unsafe.SizeOf<T>()));

    internal uint Read(uint address, int size)
    {
        uint index = GetRegisterIndex(address);
        if (index >= _registers.Length)
        {
            Trace.TraceInformation($"Out of bound read @ {address:x}");
            return 0;
        }
        if ((address & 3) != 0)
        {
            Trace.TraceInformation($"Unaligned register read @ {address:x}");
            return 0;
        }

        return _registers[index].Read(address, size);
    }

    internal void Write<T>(uint address, T data) where T : unmanaged, IBinaryInteger<T> =>
        Write(address, Unsafe.SizeOf<T>(), data);

    internal void Write<T>(uint address, int size, T data) where T : unmanaged, IBinaryInteger<T>
    {
        uint index = GetRegisterIndex(address);
        if (index >= _registers.Length)
            Trace.TraceInformation($"Out of bound write @ {address:x} = {int.CreateTruncating(data):x}");
        else if ((address & 3) != 0)
            Trace.TraceInformation($"Unaligned register write @ {address:x} = {int.CreateTruncating(data):x}");
        else
            _registers[index].Write(address, size, uint.CreateTruncating(data));
    }
}
