using RetroMediaLab.Chips.Dreamcast;
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.Controllers.Sega.GdRom;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Memory.Flash;
using RetroMediaLab.Chips.Dreamcast.Holly;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static unsafe partial class DreamcastReios
{
    private const uint BiosSyscallSystem = 0x8c0000b0;
    private const uint BiosSyscallFont = 0x8c0000b4;
    private const uint BiosSyscallFlashRom = 0x8c0000b8;
    private const uint BiosSyscallGd = 0x8c0000bc;
    private const uint BiosSyscallGd2 = 0x8c0000c0;
    private const uint BiosSyscallMisc = 0x8c0000e0;
    private const uint BiosEntryPointGd2 = 0x8c0010f0;
    private const uint SystemInfoIdAddress = 0x8c001010;
    private const uint FontTableAddress = 0xa0100020;

    private static DreamcastMemoryChip _flashRom = null!;
    private static uint _baseFad = 45150;
    private static bool _descramble;
    private static uint _bootSectors;
    private static Sh4Context Context => Sh4Context.Active;

    private static void PreInit()
    {
        var disc = GdRomMedia.CurrentDisc;
        if (disc is not null)
        {
            GdRomDiscType type = GdRomMedia.GetDiscType();
            _baseFad = GdRomMedia.GetBaseFad(disc, type);
            _descramble = type != GdRomDiscType.GdRom;
        }
    }

    private static bool LocateBootFile(string bootFileName)
    {
        var disc = GdRomMedia.CurrentDisc;
        if (disc is null)
        {
            Debug.WriteLine("No disk loaded");
            return false;
        }

        PreInit();
        GdRomMedia.ReadSector(Context.AddressSpace.GetWritableMemoryPointer(0x8c008000, 16 * 2048), _baseFad, 16, 2048);

        var iso = new DreamcastIsoFileSystem(disc);
        var root = iso.GetRoot();
        if (root is null)
        {
            Debug.WriteLine("ISO file system root not found");
            return false;
        }
        var boot = root.GetEntry(bootFileName.TrimEnd());
        if (boot is null || boot.IsDirectory)
        {
            Debug.WriteLine($"Boot file '{bootFileName}' not found");
            return false;
        }
        var bootFile = (DreamcastIsoFileSystem.File)boot;

        uint offset = 0;
        uint size = bootFile.Size;
        if (IpMetadata.WinCe == (byte)'1' && !_descramble)
        {
            bootFile.Read(new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8ce01000, 2048), 2048));
            offset = 2048;
            size -= offset;
        }
        _bootSectors = size / 2048;
        byte* destination = Context.AddressSpace.GetWritableMemoryPointer(0x8c010000, size);
        if (destination == null)
        {
            Debug.WriteLine($"Boot file too large: {size}");
            return false;
        }

        var output = new Span<byte>(destination, (int)size);
        if (_descramble)
        {
            byte[] buffer = new byte[size];
            bootFile.Read(buffer, offset);
            DreamcastDescrambler.Descramble(buffer, output, size);
        }
        else
        {
            bootFile.Read(output, offset);
        }

        Span<byte> data = stackalloc byte[24];
        data.Clear();
        for (uint i = 0; i < 8; i++)
            data[(int)i] = Context.AddressSpace.Read8WithoutMmu(0x0021a056 + i);
        for (uint i = 0; i < 5; i++)
            data[8 + (int)i] = Context.AddressSpace.Read8WithoutMmu(0x0021a000 + i);
        var syscfg = new DreamcastFlashSystemConfiguration();
        int result = ((DreamcastFlashChip)_flashRom).ReadBlock(
            DreamcastFlashChip.UserPartition, DreamcastFlashChip.UserSystemConfiguration, ref syscfg);
        if (result == 0)
            Debug.WriteLine("Can't read system settings from flash");
        else
            MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in syscfg, 1))
                .Slice(sizeof(ushort), 8).CopyTo(data[16..]);
        data.CopyTo(Context.AddressSpace.GetMemory(0x8c000068, 24));
        return true;
    }

    internal static IpMeta IpMetadata { get; } = new();

    internal static partial void DiskId()
    {
        if (!GdRomMedia.IsLoaded())
        {
            IpMetadata.Data.Clear();
            return;
        }
        PreInit();
        byte* buffer = stackalloc byte[2048];
        GdRomMedia.ReadSector(buffer, _baseFad, 1, 2048);
        new ReadOnlySpan<byte>(buffer, IpMeta.Size).CopyTo(IpMetadata.Data);
        Debug.WriteLine($"hardware {Encoding.ASCII.GetString(IpMetadata.HardwareId)} maker {Encoding.ASCII.GetString(IpMetadata.MakerId)} ks {Encoding.ASCII.GetString(IpMetadata.Ks)} type {Encoding.ASCII.GetString(IpMetadata.DiscType)} num {Encoding.ASCII.GetString(IpMetadata.DiscNumber)} area {Encoding.ASCII.GetString(IpMetadata.AreaSymbols)} ctrl {Encoding.ASCII.GetString(IpMetadata.Control)} dev {(char)IpMetadata.Dev} vga {(char)IpMetadata.Vga} wince {(char)IpMetadata.WinCe} product {Encoding.ASCII.GetString(IpMetadata.ProductNumber)} version {Encoding.ASCII.GetString(IpMetadata.ProductVersion)} date {Encoding.ASCII.GetString(IpMetadata.ReleaseDate)} boot {Encoding.ASCII.GetString(IpMetadata.BootFileName)} softco {Encoding.ASCII.GetString(IpMetadata.SoftwareCompany)} name {Encoding.ASCII.GetString(IpMetadata.SoftwareName)}");
    }

    private static void SysSystem()
    {
        Span<uint> r = Context.Registers;
        uint command = r[7];
        switch (command)
        {
            case 0:
            {
                Debug.WriteLine("reios_sys_system: SYSINFO_INIT");
                Span<byte> data = stackalloc byte[24];
                data.Clear();
                for (uint i = 0; i < 8; i++)
                    data[(int)i] = _flashRom.Read8(0x1a056 + i);
                for (uint i = 0; i < 5; i++)
                    data[8 + (int)i] = _flashRom.Read8(0x1a000 + i);
                data.CopyTo(Context.AddressSpace.GetMemory(0x8c000068, 24));
                r[0] = 0;
                break;
            }
            case 2:
                Debug.WriteLine("reios_sys_system: SYSINFO_ICON");
                r[0] = r[4] > 9 ? uint.MaxValue : 704;
                break;
            case 3:
                Debug.WriteLine("reios_sys_system: SYSINFO_ID");
                r[0] = 0x8c000068;
                break;
            default:
                Debug.WriteLine($"reios_sys_system: unhandled cmd {command}");
                r[0] = uint.MaxValue;
                break;
        }
    }

    private static void SysFont()
    {
        Span<uint> r = Context.Registers;
        uint command = r[1];
        switch (command)
        {
            case 0:
                Debug.WriteLine("FONTROM_ADDRESS");
                r[0] = FontTableAddress;
                break;
            case 1:
                Debug.WriteLine("FONTROM_LOCK");
                r[0] = 0;
                break;
            case 2:
                Debug.WriteLine("FONTROM_UNLOCK");
                r[0] = 0;
                break;
            default:
                Debug.WriteLine($"reios_sys_font cmd {command:x}");
                break;
        }
    }

    private static void SysFlashRom()
    {
        Span<uint> r = Context.Registers;
        uint command = r[7];
        switch (command)
        {
            case 0:
            {
                uint partition = r[4];
                uint destination = r[5];
                Debug.WriteLine($"reios_sys_flashrom: FLASHROM_INFO part {partition} dest {destination:x8}");
                if (partition < DreamcastFlashChip.PartitionCount)
                {
                    ((DreamcastFlashChip)_flashRom).GetPartitionInfo((int)partition, out int offset, out int size);
                    Context.WriteMemory32(destination, (uint)offset);
                    Context.WriteMemory32(destination + 4, (uint)size);
                    r[0] = 0;
                }
                else
                    r[0] = uint.MaxValue;
                break;
            }
            case 1:
            {
                uint offset = r[4];
                uint destination = r[5];
                uint size = r[6];
                Debug.WriteLine($"reios_sys_flashrom: FLASHROM_READ offs {offset:x} dest {destination:x8} size {size:x}");
                for (uint i = 0; i < size; i++)
                    Context.WriteMemory8(destination++, _flashRom.Read8(offset + i));
                r[0] = 0;
                break;
            }
            case 2:
            {
                uint offset = r[4];
                uint source = r[5];
                uint size = r[6];
                Debug.WriteLine($"reios_sys_flashrom: FLASHROM_WRITE offs {offset:x} src {source:x8} size {size:x}");
                for (uint i = 0; i < size; i++)
                    _flashRom.Data[(int)(offset + i)] &= Context.ReadMemory8(source + i);
                r[0] = size;
                break;
            }
            case 3:
            {
                uint offset = r[4];
                Debug.WriteLine($"reios_sys_flashrom: FLASHROM_DELETE offs {offset:x}");
                bool found = false;
                for (int partition = 0; partition < DreamcastFlashChip.PartitionCount; partition++)
                {
                    ((DreamcastFlashChip)_flashRom).GetPartitionInfo(partition, out int partitionOffset, out int size);
                    if (offset == (uint)partitionOffset)
                    {
                        found = true;
                        _flashRom.Data.Slice((int)offset, size).Fill(0xff);
                    }
                }
                r[0] = found ? 0 : uint.MaxValue;
                break;
            }
            default:
                Debug.WriteLine($"reios_sys_flashrom: not handled, {command}");
                break;
        }
    }

    private static void SysMisc()
    {
        Span<uint> r = Context.Registers;
        Debug.WriteLine($"reios_sys_misc - r7: 0x{r[7]:X8}, r4 0x{r[4]:X8}, r5 0x{r[5]:X8}, r6 0x{r[6]:X8}");
        switch (r[4])
        {
            case 0:
                HollySystemBus.SB_GDSTARD = 0xc010000 + _bootSectors * 2048;
                HollySystemBus.SB_IML2NRM = 0;
                r[0] = 0xc0bebc;
                PvrRegisters.VO_BORDER_COL.full = r[0];
                break;
            case 1:
                Debug.WriteLine("SYS_MISC 1");
                if (GdRomMedia.IsLoaded())
                {
                    Context.ProgramCounter = 0xa0000000;
                    Sh4HostNotifications.Notify(Sh4HostNotifications.Translate("Reboot to BIOS"), 5000);
                }
                else
                    throw new DreamcastException(Sh4HostNotifications.Translate("Reboot to BIOS"));
                break;
            case 2:
            {
                GdRomDiscType discType = GdRomMedia.GetDiscType();
                if (discType is GdRomDiscType.NoDisk or GdRomDiscType.Open)
                    r[0] = uint.MaxValue;
                else
                {
                    r[0] = 0;
                    GdRomMedia.ReadSector(Context.AddressSpace.GetWritableMemoryPointer(0x8c008100, 7 * 2048), _baseFad, 7, 2048);
                }
                break;
            }
            case 3:
                Debug.WriteLine("SYS_MISC 3");
                break;
            default:
                Debug.WriteLine($"Unknown SYS_MISC call: {r[4]}");
                break;
        }
    }

    private static void SetupSyscall(uint hookAddress, uint syscallAddress)
    {
        Context.WriteMemory32(syscallAddress, hookAddress);
        Context.WriteMemory16(hookAddress, Opcode);
        Debug.WriteLine($"Patching syscall vector {syscallAddress:X8}, points to {hookAddress:X8}");
        Debug.WriteLine($" - address {hookAddress:X8}: data {Context.ReadMemory16(hookAddress):X4} [{Opcode:X4}]");
    }

    private static void SetupState(uint bootAddress)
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

        AicaInterface.WriteAicaRegister(Aica.SCIEB_addr, (ushort)0x48);
        AicaInterface.WriteAicaRegister(Aica.SCILV0_addr, (byte)0x18);
        AicaInterface.WriteAicaRegister(Aica.SCILV1_addr, (byte)0x50);
        AicaInterface.WriteAicaRegister(Aica.SCILV2_addr, (byte)0x08);
        Sh4DreamcastRuntime.Dma.DmaOperation = 0x8201;
        if (DreamcastOptions.Broadcast.Value == 1)
            Sh4DreamcastRuntime.BusState.PortAData = 4;
        Sh4DreamcastRuntime.BusState.PortAControl = 0x000a03f0;

        Sh4Context context = Context;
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

        context.StatusRegister.Status = 0x400000f0;
        context.StatusRegister.T = true;
        context.OldStatusRegister.Status = 0x400000f0;
        context.Fpscr.Full = 0x00040001;
        context.OldFpscr.Full = 0x00040001;
    }

    private static void SetupNaomi(uint bootAddress)
    {
        Sh4Context context = Context;
        Span<uint> r = context.Registers;
        r[0] = 0x0c021000;
        r[1] = 0x0c01f820;
        r[2] = 0xa0710004;
        r[3] = 0x0c01f130;
        r[4] = 0x5bfccd08;
        r[5] = 0xa05f7000;
        r[6] = 0xa05f7008;
        r[7] = 0x00000007;
        r[8] = 0x00000000;
        r[9] = 0x00002000;
        r[10] = 0xffffffff;
        r[11] = 0x0c0e0000;
        r[12] = 0x00000000;
        r[13] = 0x00000000;
        r[14] = 0x00000000;
        r[15] = 0x0cc00000;
        context.Gbr = 0x0c2abcc0;
        context.Ssr = 0x60000000;
        context.Spc = 0x0c041738;
        context.Sgr = 0x0cbfffb0;
        context.Dbr = 0x00000fff;
        context.Vbr = 0x0c000000;
        context.ProcedureRegister = 0xac0195ee;
        context.Fpul = 0x000001e0;
        context.ProgramCounter = bootAddress;
        context.StatusRegister.Status = 0x60000000;
        context.StatusRegister.T = true;
        context.OldStatusRegister.Status = 0x60000000;
        context.Fpscr.Full = 0x00040001;
        context.OldFpscr.Full = 0x00040001;
    }

    private static void Boot()
    {
        Debug.WriteLine("-----------------");
        Debug.WriteLine("REIOS: Booting up");
        Debug.WriteLine("-----------------");

        new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8c000000, 64 * 1024), 64 * 1024).Fill(0xff);
        SetupSyscall(0x8c001000, BiosSyscallSystem);
        SetupSyscall(0x8c001002, BiosSyscallFont);
        SetupSyscall(0x8c001004, BiosSyscallFlashRom);
        SetupSyscall(0x8c001006, BiosSyscallGd);
        SetupSyscall(BiosEntryPointGd2, BiosSyscallGd2);
        SetupSyscall(0x8c001008, BiosSyscallMisc);

        Context.WriteMemory32(0x80800000, 0xeafffffe);
        string path = DreamcastSettings.Content.Path;
        if (DreamcastHostStorage.GetFileExtension(path) == "elf")
        {
            if (!DreamcastElfLoader.LoadElf(path))
                throw new DreamcastException(Sh4HostNotifications.Translate("Failed to open ELF %s").Replace("%s", path, StringComparison.Ordinal));
            SetupState(0x8c010000);
        }
        else if (DreamcastSettings.Platform.IsConsole)
        {
            ReadOnlySpan<byte> filename = IpMetadata.BootFileName;
            int terminator = filename.IndexOf((byte)0);
            if (terminator >= 0)
                filename = filename[..terminator];
            string bootFile = Encoding.ASCII.GetString(filename);
            if (bootFile.Length == 0 || !LocateBootFile(bootFile))
                throw new DreamcastException(Sh4HostNotifications.Translate("Failed to locate bootfile %s").Replace("%s", bootFile, StringComparison.Ordinal));
            SetupState(0xac008300);
        }
        else
        {
            Sh4HostRuntime.Verify(DreamcastSettings.Platform.IsNaomi);
            var cartridge = DreamcastHost.RequireArcadeDevices().Cartridge;
            if (cartridge is null)
            {
                Debug.WriteLine("No cartridge loaded");
                return;
            }
            uint dataSize = 4;
            uint* sizePointer = (uint*)cartridge.GetPointer(0x368, ref dataSize);
            if (sizePointer == null || dataSize != 4)
                throw new DreamcastException(Sh4HostNotifications.Translate("Naomi boot failure"));

            uint size = *sizePointer;
            dataSize = 1;
            if (size > DreamcastSettings.Platform.RamSize || cartridge.GetPointer(size - 1, ref dataSize) == null)
                throw new DreamcastException(Sh4HostNotifications.Translate("Invalid cart size"));

            dataSize = size;
            Context.AddressSpace.WriteBlockWithoutMmu(0x0c020000, (uint*)cartridge.GetPointer(0, ref dataSize), size);
            SetupNaomi(0x0c021000);
        }
    }

    private static uint SyscallAddress(uint address) => (address & 0x1fffffff) | 0x80000000;

    private static readonly Dictionary<uint, Action> Hooks = new()
    {
        [SyscallAddress(0xa0000000)] = Boot,
        [SyscallAddress(0x8c001000)] = SysSystem,
        [SyscallAddress(0x8c001002)] = SysFont,
        [SyscallAddress(0x8c001004)] = SysFlashRom,
        [SyscallAddress(0x8c001006)] = DreamcastGdRomHle.Op,
        [SyscallAddress(0x8c001008)] = SysMisc,
        [SyscallAddress(BiosEntryPointGd2)] = DreamcastGdRomHle.Op,
    };

    internal static partial void Trap(Sh4Context context, uint opcode)
    {
        Sh4HostRuntime.Verify(opcode == Opcode);
        uint pc = context.ProgramCounter - 2;
        uint mapped = SyscallAddress(pc);
        if (!Hooks.TryGetValue(mapped, out Action? hook))
        {
            Debug.WriteLine($"Unknown trap vector {mapped:x8} pc {pc:x8}");
            return;
        }

        hook();
        if (pc == context.ProgramCounter - 2)
            context.ProgramCounter = context.ProcedureRegister;
    }

    internal static partial void SetFlash(DreamcastMemoryChip flash) => _flashRom = flash;

    internal static partial void Reset(Span<byte> rom)
    {
        int biosSize = (int)DreamcastSettings.Platform.BiosSize;
        rom[..biosSize].Clear();
        new Span<byte>(Context.AddressSpace.GetWritableMemoryPointer(0x8c000000, DreamcastSettings.Platform.RamSize),
            (int)DreamcastSettings.Platform.RamSize).Clear();

        BinaryPrimitives.WriteUInt16LittleEndian(rom, Opcode);
        BinaryPrimitives.WriteUInt32LittleEndian(rom[0x44c..], 0xe303d463);
        BinaryPrimitives.WriteUInt32LittleEndian(rom[0x1c..], 0x71294118);
        BinaryPrimitives.WriteUInt32LittleEndian(rom[0x8..], 0x44094409);

        Span<byte> font = rom[(int)(FontTableAddress % (uint)biosSize)..];
        font[..536496].Clear();
        byte[]? fontData = DreamcastResources.Load("fonts/biosfont.bin");
        if (fontData is not null)
            fontData.CopyTo(font);

        DreamcastGdRomHle.Reset();
    }
}
