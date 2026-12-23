using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Unicode;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Firmware;

internal sealed unsafe partial class DreamcastNvMemory
{
    private DreamcastMemoryChip _rom = null!;
    private DreamcastFlashChip _flash = null!;

    private readonly Sh4MachinePlatform Platform;
    private readonly Func<uint> _readRtc;
    internal DreamcastNvMemory(Sh4MachinePlatform platform, Func<uint> readRtc)
    {
        Platform = platform;
        _readRtc = readRtc;
    }
    private Bindings _bindings = null!;


    internal void Bind(Bindings bindings) => _bindings = bindings;

    private void AddIspToNvMemory(DreamcastFlashChip flash, string? username)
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
                Trace.TraceWarning(ErrorMessages.FlashSettingsSaveFailed(nameof(DreamcastFlashChip.UserIsp1)));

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
                Trace.TraceWarning(ErrorMessages.FlashSettingsSaveFailed(nameof(DreamcastFlashChip.UserIsp2)));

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
                Trace.TraceWarning(ErrorMessages.FlashSettingsSaveFailed(nameof(DreamcastFlashChip.UserIsp1)));

            DreamcastFlashIsp2Block isp2 = default;
            flash.ReadBlock(user, isp2Id, ref isp2);
            WriteUsername(username!, new Span<byte>(isp2.Username, 28));
            if (flash.WriteBlock(user, isp2Id, in isp2) != 1)
                Trace.TraceWarning(ErrorMessages.FlashSettingsSaveFailed(nameof(DreamcastFlashChip.UserIsp2)));
        }

        DreamcastFlashBbaBlock bba = default;
        if (flash.ReadBlock(user, bbaId, ref bba) == 0
            || !new ReadOnlySpan<byte>(bba.Sega, 4).SequenceEqual("SEGA"u8)
            || bba.Netmask == 0)
        {
            "SEGA"u8.CopyTo(new Span<byte>(bba.Sega, 4));
            bba.Netmask = 0xffffff00;
            if (flash.WriteBlock(user, bbaId, in bba) != 1)
                Trace.TraceWarning(ErrorMessages.FlashSettingsSaveFailed(nameof(DreamcastFlashChip.UserBba)));
        }
    }

    private void WriteUsername(string username, Span<byte> destination)
    {
        ReadOnlySpan<char> source = username.AsSpan();
        int terminator = source.IndexOf('\0');
        if (terminator >= 0)
            source = source[..terminator];
        destination.Clear();
        Utf8.FromUtf16(source, destination[..^1], out _, out _);
    }

    private void FixUpDcFlash()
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

        if (flash.HasSystemSettings())
            AddIspToNvMemory(flash, settings.IspUsername);

        uint now = _readRtc();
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

    private void LoadFlash()
    {
        _flash.Data.Fill(0xff);
        string? path = _bindings.FindFlash("", SystemSettingsFileName);
        bool loaded = !string.IsNullOrEmpty(path) && _flash.Load(path);
        string savedPath = _bindings.GetFlashSavePath("", SystemSettingsFileName);
        bool savedImage = loaded && string.Equals(Path.GetFullPath(path!),
            Path.GetFullPath(savedPath), OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        if (!savedImage || !_flash.HasSystemSettings())
            _flash.ResetUserSettings();
        FixUpDcFlash();
        SaveFiles(force: true);
        if (!loaded)
            Trace.TraceInformation(ErrorMessages.FlashSaveMissing());
    }

    /// <summary>Loads the flash and attempts the native BIOS, optionally installing HLE after failure.</summary>
    /// <returns>Whether the native BIOS was loaded; false also identifies the optional HLE fallback.</returns>
    internal bool LoadFiles(bool useHleOnFailure = false)
    {
        LoadFlash();
        bool nativeLoaded = LoadNativeBios();
        if (!nativeLoaded && useHleOnFailure)
        {
            if (!_flash.HasSystemSettings())
                throw new DreamcastException(ErrorMessages.DreamcastRealBiosRequired());
            _bindings.ResetFirmware(_rom.Data);
        }
        return nativeLoaded;
    }

    private bool LoadNativeBios() =>
        _rom.Load(RomPrefix, "%boot.bin;%bios.bin", "bootrom", _bindings.FindFlash);

    internal void SaveFiles(bool force = false)
    {
        if ((force || _flash.IsModified)
            && _flash.Save("", SystemSettingsFileName, "nvmem", _bindings.GetFlashSavePath))
            _flash.MarkSaved();
    }

    internal void MarkFlashModified() => _flash.MarkModified();

    internal bool LoadHle()
    {
        LoadFlash();
        if (!_flash.HasSystemSettings())
        {
            if (!LoadNativeBios())
                throw new DreamcastException(ErrorMessages.DreamcastRealBiosRequired());
            return false;
        }
        _bindings.ResetFirmware(_rom.Data);
        return true;
    }
    public uint ReadFlash(uint address, uint size) => _flash.Read(address, size);
    public void WriteFlash(uint address, uint data, uint size) => _flash.Write(address, data, size);
    internal Span<byte> GetFlashData() => _flash.Data;
    public uint ReadBios(uint address, uint size) => _rom.Read(address, size);

    public bool TryReadRomLiteral(uint offset, uint size, out uint value)
    {
        value = 0;
        if (_rom is not DreamcastRomChip rom || offset + size > Math.Min(rom.Size, NativeRomCodeLimit))
            return false;
        value = rom.Read(offset, size);
        value = size switch { 1 => unchecked((uint)(sbyte)value), 2 => unchecked((uint)(short)value), _ => value };
        return true;
    }
    internal Span<byte> GetBiosData() => _rom.Data;

    public void Init()
    {
        if (!Platform.IsConsole)
            throw new NotSupportedException(ErrorMessages.ContentRefused());
        _rom = new DreamcastRomChip(Platform.BiosSize);
        _flash = new DreamcastFlashChip(Platform.FlashSize);
        _bindings.SetFirmwareFlash(_flash);
    }
    public void Term()
    {
        _rom = null!;
        _flash = null!;
    }

    public void Reset()
    {
        _rom.Reset();
        _flash.Reset();
    }

    internal void Serialize(BinaryWriter writer)
    {
        _rom.Serialize(writer);
        _flash.Serialize(writer);
    }

    internal void Deserialize(BinaryReader reader)
    {
        _rom.Deserialize(reader);
        _flash.Deserialize(reader);
    }
    public bool TryGetRomCodeMemory(uint offset, uint length, out ReadOnlyMemory<byte> memory)
    {
        memory = default;
        if (_rom is not DreamcastRomChip rom || length == 0 ||
            (ulong)offset + length > Math.Min(rom.Size, NativeRomCodeLimit))
            return false;
        memory = rom.ReadOnlyData.Slice(checked((int)offset), checked((int)length));
        return true;
    }

}
