namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static unsafe partial class PvrMemory
{
    private static readonly uint[] DefaultBusModes = new uint[BusModeCount];
    private static uint[] _busAccessModes = DefaultBusModes;
    private static int _busModeIndex;

    public static void BindTextureAccessModes(uint[] registers, int firstRegister)
    {
        ArgumentNullException.ThrowIfNull(registers);
        if (firstRegister < 0 || firstRegister > registers.Length - BusModeCount)
            throw new ArgumentOutOfRangeException(nameof(firstRegister));
        _busAccessModes = registers;
        _busModeIndex = firstRegister;
    }

    public static void UnbindTextureAccessModes(uint[] registers)
    {
        if (ReferenceEquals(_busAccessModes, registers))
        {
            _busAccessModes = DefaultBusModes;
            _busModeIndex = 0;
        }
    }

    private static uint GetTextureAccessMode(bool upper) =>
        _busAccessModes[_busModeIndex + (upper ? 1 : 0)];

    private static Action<uint, uint>? _protectHostMemory;
    private static Action<uint, uint>? _unprotectHostMemory;
    private static Func<nuint, uint>? _getHostOffset;

    public static object ManagedWriteLock => PvrTextureCache.VramLock;
    public static Action<uint, uint> PrepareManagedWrite => PvrTextureCache.PrepareManagedWrite;
    public static Action<uint, uint> PrepareManagedWriteLocked => PvrTextureCache.PrepareManagedWriteLocked;

    public static void BindHostMemory(
        Action<uint, uint> protect,
        Action<uint, uint> unprotect,
        Func<nuint, uint> getOffset)
    {
        _protectHostMemory = protect;
        _unprotectHostMemory = unprotect;
        _getHostOffset = getOffset;
    }

    public static void UnbindHostMemory()
    {
        _protectHostMemory = null;
        _unprotectHostMemory = null;
        _getHostOffset = null;
    }

    internal static void ProtectHostMemory(uint address, uint size) =>
        _protectHostMemory?.Invoke(address, size);

    internal static void UnprotectHostMemory(uint address, uint size) =>
        _unprotectHostMemory?.Invoke(address, size);

    internal static uint GetHostOffset(nuint address)
    {
        if (_getHostOffset is { } getOffset)
            return getOffset(address);

        nuint offset = address - (nuint)VramPointer;
        return offset < VramSize ? (uint)offset : uint.MaxValue;
    }

    public static bool HandleLockedWrite(nuint address) =>
        PvrTextureCache.VramLockedWrite((byte*)address);
}
