using System.IO;
using System.Diagnostics;
using System.Text;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed unsafe partial class DreamcastReios
{
    private void PreInit()
    {
        var disc = _owner.GdRom.Media.GetMountedDisc();
        if (disc is not null)
        {
            _baseFad = disc.BaseFad;
            _descramble = !disc.IsGdRom;
        }
    }

    private bool LocateBootFile(string bootFileName)
    {
        var disc = _owner.GdRom.Media.GetMountedDisc();
        if (disc is null)
        {
            Debug.WriteLine(ErrorMessages.BootDiscMissing());
            return false;
        }

        PreInit();
        _owner.GdRom.Media.ReadSector(Context.AddressSpace.GetWritableMemoryPointer(0x8c008000, 16 * 2048), _baseFad, 16, 2048);

        using Stream? bootFile = _owner.DiscSession.OpenRootFile(_baseFad, bootFileName.TrimEnd());
        if (bootFile is null)
        {
            Debug.WriteLine(ErrorMessages.BootFileMissing(bootFileName));
            return false;
        }
        if (bootFile.Length > uint.MaxValue)
        {
            Debug.WriteLine(ErrorMessages.BootFileTooLarge(uint.MaxValue));
            return false;
        }
        uint size = (uint)bootFile.Length;
        if (size == 0)
            return false;
        if (IpMetadata.WinCe == (byte)'1' && !_descramble)
        {
            if (size <= 2048)
                return false;
            bootFile.ReadExactly(new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8ce01000, 2048), 2048));
            size -= 2048;
        }
        _bootSectors = size / 2048;
        byte* destination = Context.AddressSpace.GetWritableMemoryPointer(0x8c010000, size);
        if (destination == null)
        {
            Debug.WriteLine(ErrorMessages.BootFileTooLarge(size));
            return false;
        }

        var output = new Span<byte>(destination, (int)size);
        if (_descramble)
        {
            byte[] buffer = new byte[size];
            bootFile.ReadExactly(buffer);
            DreamcastDescrambler.Descramble(buffer, output);
        }
        else
        {
            bootFile.ReadExactly(output);
        }

        Span<byte> data = stackalloc byte[24];
        data.Clear();
        for (uint i = 0; i < 8; i++)
            data[(int)i] = Context.AddressSpace.Read8WithoutMmu(0x0021a056 + i);
        for (uint i = 0; i < 5; i++)
            data[8 + (int)i] = Context.AddressSpace.Read8WithoutMmu(0x0021a000 + i);
        if (!_flashRom.TryReadSystemSettings(data[16..]))
            Debug.WriteLine(ErrorMessages.BootFlashSettingsMissing());
        data.CopyTo(new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8c000068, 24), 24));
        return true;
    }

    internal BootMetadata IpMetadata { get; } = new();

    internal void DiskId()
    {
        if (!_owner.GdRom.Media.IsLoaded())
        {
            IpMetadata.Data.Clear();
            return;
        }
        PreInit();
        byte* buffer = stackalloc byte[2048];
        _owner.GdRom.Media.ReadSector(buffer, _baseFad, 1, 2048);
        new ReadOnlySpan<byte>(buffer, BootMetadata.Size).CopyTo(IpMetadata.Data);
        Debug.WriteLine($"{nameof(DiskId)}: {Encoding.ASCII.GetString(IpMetadata.Data)}");
    }

    private void SetupSyscall(uint hookAddress, uint syscallAddress)
    {
        Context.WriteMemory32(syscallAddress, hookAddress);
        Context.WriteMemory16(hookAddress, Opcode);
        Debug.WriteLine($"{nameof(SetupSyscall)}: {syscallAddress:X8} {hookAddress:X8} {Opcode:X4}");
    }

    private void SetupState(uint bootAddress)
    {
        short* current = (short*)Context.AddressSpace.GetMemoryPointer(0x8c0010f0, 2);
        int checksum = unchecked((int)0xfff937d1);
        for (int i = 0; i < 10; i++)
            checksum -= *current++;
        current += 0xee - 1;
        for (int i = 0; i < 3; i++)
            checksum += *current++;
        current += 0x347 - 1;
        for (int i = 0; i < 11; i++)
            checksum -= *current++;
        current += 0xbf8 - 1;
        for (int i = 0; i < 98; i++)
        {
            *current = (short)(checksum < 0 ? Math.Min(-checksum, 32767) : Math.Max(-checksum, -32768));
            checksum += *current++;
        }

        _owner.AicaChip.WriteInterruptConfiguration(0x48, 0x18, 0x50, 0x08);
        _owner.Sh4.WriteDmaOperation(0x8201);
        if (_owner.Options.Broadcast.Value == 1)
            _owner.Sh4.WritePortAData(4);
        _owner.Sh4.WritePortAControl(0x000a03f0);

        Sh4FirmwareContext context = Context;
        context.Registers[15] = 0x8d000000;
        context.Gbr = 0x8c000000;
        context.Ssr = 0x40000001;
        context.Spc = 0x8c000776;
        context.Sgr = 0x8d000000;
        context.Dbr = 0x8c000010;
        context.Vbr = 0x8c000000;
        context.ProcedureRegister = 0xac00043c;
        context.Fpul = 0;
        context.ProgramCounter = bootAddress;

        context.SetBootStatus(0x400000f0, true, 0x00040001);
    }

    private void Boot()
    {
        Debug.WriteLine(nameof(DreamcastReios) + "." + nameof(Boot));

        new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8c000000, 64 * 1024), 64 * 1024).Fill(0xff);
        SetupSyscall(0x8c001000, BiosSyscallSystem);
        SetupSyscall(0x8c001002, BiosSyscallFont);
        SetupSyscall(0x8c001004, BiosSyscallFlashRom);
        SetupSyscall(0x8c001006, BiosSyscallGd);
        SetupSyscall(BiosEntryPointGd2, BiosSyscallGd2);
        SetupSyscall(0x8c001008, BiosSyscallMisc);

        Context.WriteMemory32(0x80800000, 0xeafffffe);
        string path = _owner.Settings.Content.Path;
        if (_owner.HostStorage.GetFileExtension(path) == "elf")
        {
            if (!DreamcastElfLoader.LoadElf(Context.AddressSpace, path, out uint entryPoint))
                throw new DreamcastException(ErrorMessages.ContentRefused() + Environment.NewLine + path);
            SetupState(entryPoint);
        }
        else
        {
            ReadOnlySpan<byte> filename = IpMetadata.BootFileName;
            int terminator = filename.IndexOf((byte)0);
            if (terminator >= 0)
                filename = filename[..terminator];
            string bootFile = Encoding.ASCII.GetString(filename);
            if (bootFile.Length == 0 || !LocateBootFile(bootFile))
                throw new DreamcastException(ErrorMessages.BootFileMissing(bootFile));
            SetupState(0xac008300);
        }
    }

}
