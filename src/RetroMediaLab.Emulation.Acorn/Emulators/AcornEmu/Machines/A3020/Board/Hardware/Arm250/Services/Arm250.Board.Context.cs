using Arm250BoardConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Constants.Arm250BoardConstants;
using System.IO;
using RetroMediaLab.Emulation.Interfaces;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Machines.A3020.Board.Hardware.Arm250.Services;

internal sealed partial class Arm250Board
{
    private const uint ContextSignature = 0xa2bd0001;

    private sealed class ContextState
    {
        internal byte ParallelData, ParallelControl, Joystick1, Joystick2;
        internal byte[] Floppy = [], Serial = [], Ide = [], Disk = [];
        internal IEmulationDiskImage? Image;
    }

    internal byte[] SaveContext()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(ContextSignature); writer.Write(0); writer.Write(Arm250BoardConstants.ContextModel);
        writer.Write(SuperIo.ParallelDataLatch); writer.Write(SuperIo.ParallelControlLatch); writer.Write(Joystick1); writer.Write(Joystick2);
        WritePart(writer, Floppy.SaveContext());
        WritePart(writer, SuperIo.SaveSerialContext());
        WritePart(writer, Ide?.SaveContext() ?? []);
        var image = Ide is null ? null : _hardDiskImages(0);
        writer.Write(image is not null);
        if (image is not null)
        {
            writer.Write(image.SourcePath ?? ""); writer.Write(image.FormatId); writer.Write(image.IsReadOnly);
            writer.Write(image.SectorSize); writer.Write(image.SectorCount);
            writer.Write(image.Cylinders); writer.Write(image.Heads); writer.Write(image.SectorsPerTrack);
            if (image.SectorSize != 512) throw new NotSupportedException("ARM250 IDE requires 512-byte sectors.");
            // Fail before iterating if the binary context cannot hold this medium.
            _ = checked((int)(image.SectorCount * 512));
            for (long sector = 0; sector < image.SectorCount; sector++)
            {
                var data = image.ReadSectorAsync(sector).GetAwaiter().GetResult().Data;
                if (data.Length != 512) throw new InvalidDataException("Invalid IDE sector length.");
                writer.Write(data.Span);
            }
        }
        writer.Flush();
        int length = checked((int)stream.Length);
        stream.Position = 4; writer.Write(length); writer.Flush();
        return stream.ToArray();
    }

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or OverflowException)
        { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        using var stream = new MemoryStream(context.ToArray(), writable: false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadUInt32() != ContextSignature || reader.ReadInt32() != context.Length || reader.ReadByte() != Arm250BoardConstants.ContextModel)
            throw new InvalidDataException("Incompatible ARM250 board context.");
        var state = new ContextState
        {
            ParallelData = reader.ReadByte(), ParallelControl = reader.ReadByte(),
            Joystick1 = reader.ReadByte(), Joystick2 = reader.ReadByte(),
            Floppy = ReadPart(reader), Serial = ReadPart(reader), Ide = ReadPart(reader)
        };
        if (state.ParallelControl > 0x3f || !Floppy.CanLoadContext(state.Floppy) || !SuperIo.CanLoadSerialContext(state.Serial) ||
            (Ide is null ? state.Ide.Length != 0 : !Ide.CanLoadContext(state.Ide)))
            throw new InvalidDataException("Invalid ARM250 peripheral context.");
        byte present = reader.ReadByte();
        var image = Ide is null ? null : _hardDiskImages(0);
        if (present > 1 || (present != 0) != (image is not null))
            throw new InvalidDataException("Mounted IDE medium changed.");
        state.Image = image;
        if (image is not null)
        {
            string path = reader.ReadString(), format = reader.ReadString();
            byte readOnly = reader.ReadByte();
            int sectorSize = reader.ReadInt32(); long sectors = reader.ReadInt64(), cylinders = reader.ReadInt64();
            int heads = reader.ReadInt32(), sectorsPerTrack = reader.ReadInt32();
            if (path != (image.SourcePath ?? "") || format != image.FormatId || readOnly > 1 || (readOnly != 0) != image.IsReadOnly ||
                sectorSize != 512 || sectorSize != image.SectorSize || sectors != image.SectorCount ||
                cylinders != image.Cylinders || heads != image.Heads || sectorsPerTrack != image.SectorsPerTrack ||
                sectors < 0 || sectors > (stream.Length - stream.Position) / 512)
                throw new InvalidDataException("Incompatible IDE medium.");
            state.Disk = reader.ReadBytes(checked((int)(sectors * 512)));
            if (image.IsReadOnly)
                for (long sector = 0; sector < sectors; sector++)
                    if (!image.ReadSectorAsync(sector).GetAwaiter().GetResult().Data.Span
                        .SequenceEqual(state.Disk.AsSpan(checked((int)(sector * 512)), 512)))
                        throw new InvalidDataException("Read-only IDE medium changed.");
        }
        if (stream.Position != stream.Length) throw new InvalidDataException("Trailing ARM250 board data.");
        return state;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var state = ParseContext(context);
        if (state.Image is { IsReadOnly: false } image)
            for (long sector = 0; sector < image.SectorCount; sector++)
            {
                var data = state.Disk.AsSpan(checked((int)(sector * 512)), 512);
                if (!image.ReadSectorAsync(sector).GetAwaiter().GetResult().Data.Span.SequenceEqual(data))
                    image.WriteSector(sector, data);
            }
        Floppy.LoadContext(state.Floppy);
        SuperIo.LoadSerialContext(state.Serial);
        if (Ide is not null) Ide.LoadContext(state.Ide);
        SuperIo.RestoreParallelContext(state.ParallelData, state.ParallelControl);
        Joystick1 = state.Joystick1; Joystick2 = state.Joystick2;
    }

    private static void WritePart(BinaryWriter writer, byte[] bytes)
    { writer.Write(bytes.Length); writer.Write(bytes); }

    private static byte[] ReadPart(BinaryReader reader)
    {
        int size = reader.ReadInt32();
        if (size < 0 || size > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Invalid ARM250 context part.");
        return reader.ReadBytes(size);
    }
}
