using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal static class DreamcastOptions
{
    private static readonly List<Action> ResetOptions = [];
    private static string _gameId = string.Empty;
    private static bool _perGame;

    internal sealed class Option<T>
    {
        private T _configured;
        private bool _overridden;
        private readonly Action<T>? _apply;

        internal Option(T initial, Action<T>? apply = null)
        {
            _value = _configured = initial;
            _apply = apply;
            ResetOptions.Add(Reset);
        }

        private T _value;
        internal T Value
        {
            get => _value;
            set => Set(value);
        }
        internal bool IsReadOnly => _overridden && !_perGame;

        internal void Configure(T value)
        {
            _configured = value;
            Reset();
        }

        internal void Override(T value)
        {
            _overridden = true;
            Set(value);
        }

        private void Reset()
        {
            _overridden = false;
            Set(_configured);
        }

        private void Set(T value)
        {
            _value = value;
            _apply?.Invoke(value);
        }
    }

    internal static void ApplyGraphicsOptions()
    {
        if (DreamcastBoard.Instance.Holly is not { } holly)
            return;
        holly.GraphicsThreadedRendering = ThreadedRendering.Value;
        holly.GraphicsVblankPacing = VblankPacing.Value;
        holly.GraphicsNativeDepthInterpolation = NativeDepthInterpolation.Value;
        holly.GraphicsPerPixelLayers = PerPixelLayers.Value;
        holly.GraphicsEmulateFramebuffer = EmulateFramebuffer.Value;
        holly.GraphicsRenderToTextureBuffer = RenderToTextureBuffer.Value;
        holly.GraphicsScreenStretching = ScreenStretching.Value;
        holly.GraphicsExtraDepthScale = ExtraDepthScale.Value;
        holly.GraphicsTranslucentPolygonDepthMask = TranslucentPolygonDepthMask.Value;
    }

    internal static readonly Option<bool> DynarecEnabled = new(true, value => DreamcastBoard.Instance.Sh4.SetDynarecEnabled(value));
    internal static readonly Option<int> Sh4Clock = new(DreamcastHardwareDescription.CpuClockMegahertz, value => DreamcastBoard.Instance.Sh4.SetClock(value));
    internal static readonly Option<int> Cable = new(DreamcastConfigurationConstants.CompositeCable, value => DreamcastBoard.Instance.Sh4.SetCable(value));
    internal static readonly Option<int> Region = new(DreamcastConfigurationConstants.UsaRegion);
    internal static readonly Option<int> Broadcast = new(DreamcastConfigurationConstants.NtscBroadcast);
    internal static readonly Option<int> Language = new(DreamcastConfigurationConstants.EnglishLanguage);
    internal static readonly Option<bool> AutoLoadState = new(false);
    internal static readonly Option<bool> AutoSaveState = new(false);
    internal static readonly Option<int> SavestateSlot = new(0);
    internal static readonly Option<bool> ForceFreePlay = new(true);
    internal static readonly Option<bool> RenderToTextureBuffer = new(false, _ => ApplyGraphicsOptions());
    internal static readonly Option<bool> TranslucentPolygonDepthMask = new(false, _ => ApplyGraphicsOptions());
    internal static readonly Option<float> ExtraDepthScale = new(1f, _ => ApplyGraphicsOptions());
    internal static readonly Option<int> ScreenStretching = new(100, _ => ApplyGraphicsOptions());
    internal static readonly Option<bool> WidescreenGameHacks = new(false);
    internal static readonly Option<bool> ThreadedRendering = new(true, _ => ApplyGraphicsOptions());
    internal static readonly Option<bool> VblankPacing = new(false, _ => ApplyGraphicsOptions());
    internal static readonly Option<int> PerPixelLayers = new(32, _ => ApplyGraphicsOptions());
    internal static readonly Option<bool> NativeDepthInterpolation = new(false, _ => ApplyGraphicsOptions());
    internal static readonly Option<bool> EmulateFramebuffer = new(false, _ => ApplyGraphicsOptions());
    internal static readonly Option<bool> GDB = new(false);
    internal static readonly Option<bool> GDBWaitForConnection = new(false);
    internal static readonly Option<bool> UseReios = new(false);
    internal static readonly Option<bool> RamMod32MB = new(false);
    internal static readonly Option<bool> EmulateBba = new(false, DreamcastNetwork.SetBroadbandAdapterEnabled);
    internal static readonly Option<bool> GGPOEnable = new(false, DreamcastBoard.Instance.Sh4.SetRollbackEnabled);
    internal static readonly Option<int> MultiboardSlaves = new(1, MapleMachine.SetMultiboardSlaves);
    internal static readonly Option<bool> UseDCNet = new(true, DreamcastNetwork.SetDcNetEnabled);
    internal static readonly Option<string> DCNetServer = new(string.Empty);
    internal static readonly Option<string> IspUsername = new(string.Empty);
    internal static readonly Option<bool> UsePhysicalVmuMemory = new(false);
    internal static readonly Option<bool> EnableAchievements = new(false);
    internal static readonly Option<bool> AchievementsHardcoreMode = new(false);

    internal static Action<string>? LoadProfile { get; set; }

    internal static void SetGameId(string gameId) => _gameId = gameId;

    internal static void Reset()
    {
        _perGame = false;
        _gameId = string.Empty;
        foreach (Action reset in ResetOptions)
            reset();
    }

    internal static void Load(bool perGame)
    {
        _perGame = perGame && _gameId.Length != 0;
        LoadProfile?.Invoke(_perGame ? _gameId : string.Empty);
    }
}
