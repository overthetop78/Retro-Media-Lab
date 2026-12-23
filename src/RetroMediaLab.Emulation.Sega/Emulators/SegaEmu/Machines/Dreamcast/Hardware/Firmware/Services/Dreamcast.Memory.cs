using System.Diagnostics;
using System.IO;
using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal abstract class DreamcastMemoryChip(uint size)
{
    private readonly byte[] _data = new byte[size];

    internal Span<byte> Data => _data;
    internal ReadOnlyMemory<byte> ReadOnlyData => _data;
    internal uint Size { get; } = size;
    internal uint Mask { get; } = size - 1;

    internal virtual byte Read8(uint address) => _data[address & Mask];

    internal uint Read(uint address, uint size)
    {
        address &= Mask;
        uint value = 0;
        for (uint i = 0; i < size; i++)
            value |= (uint)Read8(address + i) << (int)(i * 8);
        return value;
    }

    internal virtual void Reset() { }
    internal virtual void Serialize(BinaryWriter writer) { }
    internal virtual void Deserialize(BinaryReader reader) { }

    internal bool Load(string file)
    {
        FileStream stream;
        try
        {
            stream = File.OpenRead(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        bool loaded;
        try
        {
            Span<byte> data = Data;
            loaded = stream.ReadAtLeast(data, data.Length, false) == data.Length;
        }
        finally
        {
            stream.Dispose();
        }
        return loaded;
    }

    internal bool Load(string prefix, string names, string title, Func<string, string, string?> findFlash)
    {
        string? path = findFlash(prefix, names);
        if (!string.IsNullOrEmpty(path) && Load(path))
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FirmwareImageLoaded, path, title));
            return true;
        }
        return false;
    }
}

internal abstract class DreamcastWritableChip(uint size)
    : DreamcastMemoryChip(size)
{
    internal abstract void Write(uint address, uint value, uint size);

    private bool Save(string file)
    {
        try
        {
            using FileStream stream = File.Create(file);
            stream.Write(Data);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError(ExceptionText.Get(CoreErrorResourceKeys.FirmwareImageSaveFailed, file, error.Message));
            return false;
        }
        return true;
    }

    internal bool Save(string prefix, string name, string title, Func<string, string, string> getSavePath)
    {
        string path = getSavePath(prefix, name);
        if (Save(path))
        {
            Trace.TraceInformation(ExceptionText.Get(CoreErrorResourceKeys.FirmwareImageSaved, path, title));
            return true;
        }
        return false;
    }
}

internal sealed class DreamcastRomChip(uint size) : DreamcastMemoryChip(size);
