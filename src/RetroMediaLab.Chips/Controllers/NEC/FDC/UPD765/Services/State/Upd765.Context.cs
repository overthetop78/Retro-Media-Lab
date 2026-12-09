using System.IO;
using RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Enums;
using C = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Services;

public sealed partial class Upd765
{
    /// <summary>Serializes the controller, all serial phases and drive-control state without clocking a pin.</summary>
    public byte[] SaveContext()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(C.ContextSignature);
        WriteContext(writer);
        writer.Flush();
        return stream.ToArray();
    }

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (InvalidDataException) { return false; }
        catch (IOException) { return false; }
        catch (ArgumentException) { return false; }
        catch (OverflowException) { return false; }
    }

    /// <summary>Restores atomically after validation; callbacks and borrowed drive wires are untouched.</summary>
    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var state = ParseContext(context);
        _drives.PrepareContextRestore(state.Drives);
        RestoreContext(state);
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadUInt32() != C.ContextSignature)
            throw new InvalidDataException("Unsupported UPD765 context format.");
        var state = ReadContext(reader);
        if (stream.Position != stream.Length)
            throw new InvalidDataException("Trailing UPD765 context data.");
        return state;
    }
}
