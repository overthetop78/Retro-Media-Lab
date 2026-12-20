using System.Buffers.Binary;
using System.IO;
using FloppyConstants = RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Constants.FloppyControllerConstants;

namespace RetroMediaLab.Chips.IO.ChipsAndTechnologies.SuperIO.Chip82C711.Modules.Floppy.Services;

internal sealed partial class FloppyController
{
    public int ContextSize => checked(FloppyConstants.ContextFixedSize + _drives.ContextInterruptBytes);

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
        var writer = new FloppyControllerContextWriter(destination);
        writer.Write(FloppyConstants.ContextSignature);
        WriteContext(ref writer);
    }

    public bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        if (context.Length < FloppyConstants.ContextFixedSize ||
            BinaryPrimitives.ReadUInt32LittleEndian(context) != FloppyConstants.ContextSignature)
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
        var reader = new FloppyControllerContextReader(context);
        if (reader.ReadUInt32() != FloppyConstants.ContextSignature)
            throw new InvalidDataException("Unsupported UPD765 context format.");
        var state = ReadContext(ref reader);
        if (reader.Remaining != 0)
            throw new InvalidDataException("Trailing UPD765 context data.");
        return state;
    }
}
