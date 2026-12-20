using System.Buffers.Binary;
using System.IO;
using Upd765Constants = RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Constants.Upd765Constants;

namespace RetroMediaLab.Chips.Controllers.NEC.FDC.UPD765.Common.Services;

public abstract partial class Upd765
{
    public int ContextSize => checked(Upd765Constants.ContextFixedSize + _drives.ContextInterruptBytes);

    public byte[] SaveContext()
    {
        var context = new byte[ContextSize];
        SaveContext(context);
        return context;
    }

    public void SaveContext(Span<byte> destination)
    {
        if (destination.Length < ContextSize)
            throw new ArgumentException("The destination is too small for the UPD765 context.", nameof(destination));
        var writer = new Upd765ContextWriter(destination);
        writer.Write(Upd765Constants.ContextSignature);
        WriteContext(ref writer);
    }

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        if (context.Length < Upd765Constants.ContextFixedSize ||
            BinaryPrimitives.ReadUInt32LittleEndian(context) != Upd765Constants.ContextSignature)
            return false;
        try { ParseContext(context); return true; }
        catch (InvalidDataException) { return false; }
        catch (IOException) { return false; }
        catch (ArgumentException) { return false; }
        catch (OverflowException) { return false; }
    }

    public void LoadContext(ReadOnlySpan<byte> context)
    {
        var state = ParseContext(context);
        _drives.PrepareContextRestore(state.Drives);
        RestoreContext(state);
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var reader = new Upd765ContextReader(context);
        if (reader.ReadUInt32() != Upd765Constants.ContextSignature)
            throw new InvalidDataException("Unsupported UPD765 context format.");
        var state = ReadContext(ref reader);
        if (reader.Remaining != 0)
            throw new InvalidDataException("Trailing UPD765 context data.");
        return state;
    }
}
