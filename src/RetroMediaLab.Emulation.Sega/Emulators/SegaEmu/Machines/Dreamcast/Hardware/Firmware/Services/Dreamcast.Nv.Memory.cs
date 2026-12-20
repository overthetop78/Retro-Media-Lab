using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using RetroMediaLab.Chips.Audio.Yamaha.AICA;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal static unsafe partial class DreamcastNvMemory
{
    private static DreamcastMemoryChip _rom = null!;
    private static DreamcastWritableChip _flash = null!;

    private static Sh4MachinePlatform Platform => DreamcastBoard.Instance.Sh4.Platform;
    private static Bindings _bindings = null!;

    internal static bool BiosLoaded { get; set; }

    internal static void Bind(Bindings bindings) => _bindings = bindings;

    private static string GetRomPrefix() => Platform.System switch
    {
        Sh4PlatformSystem.Dreamcast => "dc_",
        Sh4PlatformSystem.Naomi => "naomi_",
        Sh4PlatformSystem.Naomi2 => "naomi2_",
        Sh4PlatformSystem.Atomiswave => "aw_",
        _ => ""
    };

    private static void AddIspToNvMemory(DreamcastFlashChip flash, string? username)
    {
        const int user = DreamcastFlashChip.UserPartition;
        const int internet = DreamcastFlashChip.UserInternet;
        const int isp1Id = DreamcastFlashChip.UserIsp1;
        const int isp2Id = DreamcastFlashChip.UserIsp2;
        const int bbaId = DreamcastFlashChip.UserBba;
        DreamcastFlashUserBlock block = default;
        Span<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref block, 1));
        bool hasUsername = !string.IsNullOrEmpty(username) && username[0] != '\0';

        if (flash.ReadBlock(user, internet, ref block) == 0)
        {
            bytes.Clear();
            "PWBrowser"u8.CopyTo(bytes[2..]);
            bytes[12] = 0x1c;
            flash.WriteBlock(user, internet, in block);

            bytes.Clear();
            flash.WriteBlock(user, internet + 1, in block);
            "AT&F"u8.CopyTo(bytes[32..]);
            flash.WriteBlock(user, internet + 2, in block);
            bytes.Clear();
            flash.WriteBlock(user, internet + 3, in block);
            bytes[27..].Fill(0xff);
            bytes[10] = 1;
            bytes[14] = 1;
            bytes[16] = 1;
            bytes[19] = 6;
            bytes[26] = 5;
            flash.WriteBlock(user, internet + 4, in block);
            bytes.Fill(0xff);
            for (uint i = internet + 5; i <= 0xbf; i++)
                flash.WriteBlock(user, i, in block);

            DreamcastFlashIsp1Block isp1 = default;
            isp1.Unknown[3] = 1;
            "SEGA"u8.CopyTo(new Span<byte>(isp1.Sega, 4));
            if (!hasUsername)
                "flycast1"u8.CopyTo(new Span<byte>(isp1.Username, 28));
            else
                WriteUsername(username!, new Span<byte>(isp1.Username, 28));
            "password"u8.CopyTo(new Span<byte>(isp1.Password, 16));
            "1234567"u8.CopyTo(new Span<byte>(isp1.Phone, 8));
            if (flash.WriteBlock(user, isp1Id, in isp1) != 1)
                Trace.TraceWarning("Failed to save ISP1 information to flash RAM");

            bytes.Clear();
            flash.WriteBlock(user, isp1Id + 1, in block);
            flash.WriteBlock(user, isp1Id + 2, in block);
            "flycast@gmail.com"u8.CopyTo(bytes[2..]);
            flash.WriteBlock(user, isp1Id + 3, in block);
            bytes.Clear();
            flash.WriteBlock(user, isp1Id + 4, in block);
            bytes[60] = 1;
            flash.WriteBlock(user, isp1Id + 5, in block);

            DreamcastFlashIsp2Block isp2 = default;
            "SEGA"u8.CopyTo(new Span<byte>(isp2.Sega, 4));
            if (!hasUsername)
                "flycast2"u8.CopyTo(new Span<byte>(isp2.Username, 28));
            else
                WriteUsername(username!, new Span<byte>(isp2.Username, 28));
            "password"u8.CopyTo(new Span<byte>(isp2.Password, 16));
            "1234567"u8.CopyTo(new Span<byte>(isp2.Phone, 12));
            if (flash.WriteBlock(user, isp2Id, in isp2) != 1)
                Trace.TraceWarning("Failed to save ISP2 information to flash RAM");

            bytes.Clear();
            for (uint i = isp2Id + 1; i <= 0xea; i++)
            {
                bytes[56] = i == 0xcb ? (byte)1 : (byte)0;
                flash.WriteBlock(user, i, in block);
            }
        }
        else if (hasUsername)
        {
            DreamcastFlashIsp1Block isp1 = default;
            flash.ReadBlock(user, isp1Id, ref isp1);
            WriteUsername(username!, new Span<byte>(isp1.Username, 28));
            if (flash.WriteBlock(user, isp1Id, in isp1) != 1)
                Trace.TraceWarning("Failed to save ISP1 information to flash RAM");

            DreamcastFlashIsp2Block isp2 = default;
            flash.ReadBlock(user, isp2Id, ref isp2);
            WriteUsername(username!, new Span<byte>(isp2.Username, 28));
            if (flash.WriteBlock(user, isp2Id, in isp2) != 1)
                Trace.TraceWarning("Failed to save ISP2 information to flash RAM");
        }

        DreamcastFlashBbaBlock bba = default;
        if (flash.ReadBlock(user, bbaId, ref bba) == 0
            || !new ReadOnlySpan<byte>(bba.Sega, 4).SequenceEqual("SEGA"u8)
            || bba.Netmask == 0)
        {
            "SEGA"u8.CopyTo(new Span<byte>(bba.Sega, 4));
            bba.Netmask = 0xffffff00;
            if (flash.WriteBlock(user, bbaId, in bba) != 1)
                Trace.TraceWarning("Failed to save BBA information to flash RAM");
        }
    }

    private static void WriteUsername(string username, Span<byte> destination)
    {
        ReadOnlySpan<char> source = username.AsSpan();
        int terminator = source.IndexOf('\0');
        if (terminator >= 0)
            source = source[..terminator];
        byte[] utf8 = Encoding.UTF8.GetBytes(source.ToString());
        destination.Clear();
        utf8.AsSpan(0, Math.Min(utf8.Length, destination.Length - 1)).CopyTo(destination);
    }

    private static void FixUpDcFlash()
    {
        var flash = (DreamcastFlashChip)_flash;
        flash.Validate();
        Configuration settings = _bindings.ReadSettings();
        if (settings.Region <= 2)
        {
            _flash.Data[0x1a002] = (byte)('0' + settings.Region);
            _flash.Data[0x1a0a2] = (byte)('0' + settings.Region);
        }
        if (settings.Language <= 5)
        {
            _flash.Data[0x1a003] = (byte)('0' + settings.Language);
            _flash.Data[0x1a0a3] = (byte)('0' + settings.Language);
        }
        if (settings.Broadcast <= 3)
        {
            _flash.Data[0x1a004] = (byte)('0' + settings.Broadcast);
            _flash.Data[0x1a0a4] = (byte)('0' + settings.Broadcast);
        }

        DreamcastFlashSystemConfiguration syscfg = default;
        int result = flash.ReadBlock(DreamcastFlashChip.UserPartition, DreamcastFlashChip.UserSystemConfiguration, ref syscfg);
        if (result == 0)
        {
            MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref syscfg, 1)).Fill(0xff);
            syscfg.TimeLow = 0;
            syscfg.TimeHigh = 0;
            syscfg.TimeZone = 0;
            syscfg.Language = 0;
            syscfg.Mono = 0;
            syscfg.AutoStart = 1;
        }
        uint now = global::RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator.Instance.AicaChip.GetRtcNow();
        syscfg.TimeLow = (ushort)(now & 0xffff);
        syscfg.TimeHigh = (ushort)(now >> 16);
        if (settings.Language <= 5)
            syscfg.Language = (byte)settings.Language;

        if (flash.WriteBlock(DreamcastFlashChip.UserPartition, DreamcastFlashChip.UserSystemConfiguration, in syscfg) != 1)
            Trace.TraceWarning("Failed to save time and language to flash RAM");

        AddIspToNvMemory(flash, settings.IspUsername);

        Span<byte> id = _flash.Data[0x1a056..];
        if (id.Slice(2, 6).SequenceEqual(new byte[] { 0xff, 0xff, 0xff, 0xff, 0xff, 0xff }))
        {
            SeedRandom(now);
            byte sum = 0;
            for (int i = 0; i < 6; i++)
            {
                id[i + 2] = (byte)NextRandom();
                id[i + 0xa2] = id[i + 2];
                sum += id[i + 2];
            }
            id[1] = id[0xa1] = sum;
            id[0] = id[0xa0] = (byte)~sum;
        }
        else
        {
            byte sum = 0;
            for (int i = 0; i < 6; i++)
                sum += id[i + 2];
            id[1] = id[0xa1] = sum;
            id[0] = id[0xa0] = (byte)~sum;
        }
        id[9] = id[0xa9] = 0xfe;
    }

    [DllImport("ucrtbase.dll", EntryPoint = "srand", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SeedRandom(uint seed);

    [DllImport("ucrtbase.dll", EntryPoint = "rand", CallingConvention = CallingConvention.Cdecl)]
    private static extern int NextRandom();

    private static byte[]? LoadFlashResource(string fileName) => _bindings.LoadResource("flash/" + fileName);

    private static void LoadDefaultAwBiosFlash()
    {
        string name = _bindings.GetFileBasename(_bindings.ReadSettings().FileName) + ".nvmem2";
        byte[]? buffer = LoadFlashResource(name);
        if (buffer is not null)
            _rom.Load(buffer);
    }

    private static string GetArcadeFlashPath()
    {
        Configuration settings = _bindings.ReadSettings();
        string suffix = settings.GameId.StartsWith(" DERBY", StringComparison.Ordinal) && settings.MultiboardSlaves >= 2
            ? "-main.nvmem" : ".nvmem";
        return _bindings.GetArcadeFlashPath() + suffix;
    }

    private static bool LoadFlash()
    {
        bool loaded = true;
        Configuration settings = _bindings.ReadSettings();
        if (Platform.IsConsole)
        {
            loaded = _flash.Load(GetRomPrefix(), "%nvmem.bin", "nvram", _bindings.FindFlash);
            FixUpDcFlash();
        }
        else if (!settings.NaomiSlave)
        {
            string path = GetArcadeFlashPath();
            loaded = _flash.Load(path);
            if (!loaded)
            {
                string name = _bindings.GetFileBasename(settings.FileName) + ".nvmem";
                byte[]? buffer = LoadFlashResource(name);
                if (buffer is not null)
                {
                    _flash.Load(buffer);
                    Trace.TraceInformation($"flash/nvmem loaded from resource {name}");
                    loaded = true;
                }
            }
            else
                Trace.TraceInformation($"flash/nvmem loaded from file {path}");
        }
        if (!loaded)
            Trace.TraceInformation("flash/nvmem is missing, will create new file...");
        if (settings.GgpoEnabled)
            _flash.Digest(settings.NvMemoryDigest.Span);

        if ((Platform.System == Sh4PlatformSystem.Atomiswave))
        {
            loaded = _rom.Load(_bindings.GetArcadeFlashPath() + ".nvmem2");
            if (!loaded)
                LoadDefaultAwBiosFlash();
            if (settings.GgpoEnabled)
                _flash.Digest(settings.NvMemory2Digest.Span);
        }
        return true;
    }

    internal static partial bool LoadFiles()
    {
        LoadFlash();
        if (!Platform.IsConsole)
            return true;

        if (_rom.Load(GetRomPrefix(), "%boot.bin;%bios.bin", "bootrom", _bindings.FindFlash))
        {
            Configuration settings = _bindings.ReadSettings();
            if (settings.GgpoEnabled)
                _rom.Digest(settings.BiosDigest.Span);
            BiosLoaded = true;
            return true;
        }
        return false;
    }

    internal static partial void SaveFiles()
    {
        Configuration settings = _bindings.ReadSettings();
        if (settings.NaomiSlave || settings.DrivingSimSlave)
            return;
        if (Platform.IsConsole)
            _flash.Save(GetRomPrefix(), "nvmem.bin", "nvmem", _bindings.GetFlashSavePath);
        else
            _flash.Save(GetArcadeFlashPath());
        if ((Platform.System == Sh4PlatformSystem.Atomiswave))
            ((DreamcastWritableChip)_rom).Save(_bindings.GetArcadeFlashPath() + ".nvmem2");
    }

    internal static partial bool LoadHle()
    {
        if (!LoadFlash())
            Trace.TraceWarning("No nvmem loaded");

        _bindings.ResetFirmware(_rom.Data);
        return true;
    }

    public static partial uint ReadFlash(uint address, uint size) => _flash.Read(address, size);
    public static partial void WriteFlash(uint address, uint data, uint size) => _flash.Write(address, data, size);
    internal static partial Span<byte> GetFlashData() => _flash.Data;
    public static partial uint ReadBios(uint address, uint size) => _rom.Read(address, size);

    public static bool TryReadRomLiteral(uint offset, uint size, out uint value)
    {
        value = 0;
        if (_rom is not DreamcastRomChip rom || offset + size > Math.Min(rom.Size, NativeRomCodeLimit))
            return false;
        value = rom.Read(offset, size);
        value = size switch { 1 => unchecked((uint)(sbyte)value), 2 => unchecked((uint)(short)value), _ => value };
        return true;
    }
    public static partial void WriteAwBios(uint address, uint data, uint size) =>
        ((DreamcastWritableChip)_rom).Write(address, data, size);
    internal static partial Span<byte> GetBiosData() => _rom.Data;

    public static partial void Init()
    {
        switch (Platform.System)
        {
            case Sh4PlatformSystem.Dreamcast:
                _rom = new DreamcastRomChip(Platform.BiosSize);
                _flash = new DreamcastFlashChip(Platform.FlashSize);
                _bindings.SetFirmwareFlash(_flash);
                break;
            case Sh4PlatformSystem.Naomi:
            case Sh4PlatformSystem.Naomi2:
                _rom = new DreamcastRomChip(Platform.BiosSize);
                _flash = new DreamcastSramChip(Platform.FlashSize);
                break;
            case Sh4PlatformSystem.Atomiswave:
                _rom = new DreamcastFlashChip(Platform.BiosSize, Platform.BiosSize / 2);
                _flash = new DreamcastSramChip(Platform.FlashSize);
                break;
            case Sh4PlatformSystem.SystemSp:
                _rom = new DreamcastRomChip(Platform.BiosSize);
                _flash = new DreamcastSramChip(Platform.FlashSize);
                break;
        }
    }

    public static partial void Term()
    {
        _rom = null!;
        _flash = null!;
    }

    public static partial void Reset()
    {
        _rom.Reset();
        _flash.Reset();
    }

    internal static partial void Serialize(BinaryWriter writer)
    {
        _rom.Serialize(writer);
        _flash.Serialize(writer);
    }

    internal static partial void Deserialize(BinaryReader reader)
    {
        _rom.Deserialize(reader);
        _flash.Deserialize(reader);
    }
    public static bool TryGetRomCodeMemory(uint offset, uint length, out ReadOnlyMemory<byte> memory)
    {
        memory = default;
        if (_rom is not DreamcastRomChip rom || length == 0 ||
            (ulong)offset + length > Math.Min(rom.Size, NativeRomCodeLimit))
            return false;
        memory = rom.ReadOnlyData.Slice(checked((int)offset), checked((int)length));
        return true;
    }

}
