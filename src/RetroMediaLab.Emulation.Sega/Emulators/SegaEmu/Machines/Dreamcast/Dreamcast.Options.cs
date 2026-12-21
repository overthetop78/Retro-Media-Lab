using DreamcastBoard = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.DreamcastEmulator;
using HollyChip = RetroMediaLab.Chips.Controllers.NEC.Holly.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed class DreamcastOptions
{
    private readonly DreamcastEmulator _owner;
    private readonly List<Action> ResetOptions = [];
    private string _gameId = string.Empty;
    private bool _perGame;

    internal sealed class Option<T>
    {
        private readonly DreamcastOptions _options;
        private T _configured;
        private bool _overridden;
        private readonly Action<T>? _apply;

        internal Option(DreamcastOptions options, T initial, Action<T>? apply = null)
        {
            _options = options;
            _value = _configured = initial;
            _apply = apply;
            options.ResetOptions.Add(Reset);
        }

        private T _value;
        internal T Value
        {
            get => _value;
            set => Set(value);
        }
        internal bool IsReadOnly => _overridden && !_options._perGame;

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

    internal void ApplyGraphicsOptions()
    {
        if (_owner.Holly is not { } holly)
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

    internal readonly Option<bool> DynarecEnabled;
    internal readonly Option<int> Sh4Clock;
    internal readonly Option<int> Cable;
    internal readonly Option<int> Region;
    internal readonly Option<int> Broadcast;
    internal readonly Option<int> Language;
    internal readonly Option<bool> AutoLoadState;
    internal readonly Option<bool> AutoSaveState;
    internal readonly Option<int> SavestateSlot;
    internal readonly Option<bool> ForceFreePlay;
    internal readonly Option<bool> RenderToTextureBuffer;
    internal readonly Option<bool> TranslucentPolygonDepthMask;
    internal readonly Option<float> ExtraDepthScale;
    internal readonly Option<int> ScreenStretching;
    internal readonly Option<bool> WidescreenGameHacks;
    internal readonly Option<bool> ThreadedRendering;
    internal readonly Option<bool> VblankPacing;
    internal readonly Option<int> PerPixelLayers;
    internal readonly Option<bool> NativeDepthInterpolation;
    internal readonly Option<bool> EmulateFramebuffer;
    internal readonly Option<bool> GDB;
    internal readonly Option<bool> GDBWaitForConnection;
    internal readonly Option<bool> UseReios;
    internal readonly Option<bool> RamMod32MB;
    internal readonly Option<bool> EmulateBba;
    internal readonly Option<bool> GGPOEnable;
    internal readonly Option<int> MultiboardSlaves;
    internal readonly Option<bool> UseDCNet;
    internal readonly Option<string> DCNetServer;
    internal readonly Option<string> IspUsername;
    internal readonly Option<bool> UsePhysicalVmuMemory;
    internal readonly Option<bool> EnableAchievements;
    internal readonly Option<bool> AchievementsHardcoreMode;

    internal Action<string>? LoadProfile { get; set; }

    internal void SetGameId(string gameId) => _gameId = gameId;

    internal void Reset()
    {
        _perGame = false;
        _gameId = string.Empty;
        foreach (Action reset in ResetOptions)
            reset();
    }

    internal void Load(bool perGame)
    {
        _perGame = perGame && _gameId.Length != 0;
        LoadProfile?.Invoke(_perGame ? _gameId : string.Empty);
    }

    internal DreamcastOptions(DreamcastEmulator owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        _owner = owner;
        DynarecEnabled = new(this, true, value => _owner.Sh4.SetDynarecEnabled(value));
        Sh4Clock = new(this, DreamcastHardwareDescription.CpuClockMegahertz, value => _owner.Sh4.SetClock(value));
        Cable = new(this, DreamcastConfigurationConstants.CompositeCable, value => _owner.Sh4.SetCable(value));
        Region = new(this, DreamcastConfigurationConstants.UsaRegion);
        Broadcast = new(this, DreamcastConfigurationConstants.NtscBroadcast);
        Language = new(this, DreamcastConfigurationConstants.EnglishLanguage);
        AutoLoadState = new(this, false);
        AutoSaveState = new(this, false);
        SavestateSlot = new(this, 0);
        ForceFreePlay = new(this, true);
        RenderToTextureBuffer = new(this, false, _ => ApplyGraphicsOptions());
        TranslucentPolygonDepthMask = new(this, false, _ => ApplyGraphicsOptions());
        ExtraDepthScale = new(this, 1f, _ => ApplyGraphicsOptions());
        ScreenStretching = new(this, 100, _ => ApplyGraphicsOptions());
        WidescreenGameHacks = new(this, false);
        ThreadedRendering = new(this, true, _ => ApplyGraphicsOptions());
        VblankPacing = new(this, false, _ => ApplyGraphicsOptions());
        PerPixelLayers = new(this, 32, _ => ApplyGraphicsOptions());
        NativeDepthInterpolation = new(this, false, _ => ApplyGraphicsOptions());
        EmulateFramebuffer = new(this, false, _ => ApplyGraphicsOptions());
        GDB = new(this, false);
        GDBWaitForConnection = new(this, false);
        UseReios = new(this, false);
        RamMod32MB = new(this, false);
        EmulateBba = new(this, false, value => _owner.Network.SetBroadbandAdapterEnabled(value));
        GGPOEnable = new(this, false, _owner.Sh4.SetRollbackEnabled);
        MultiboardSlaves = new(this, 1, value => _owner.Maple.SetMultiboardSlaves(value));
        UseDCNet = new(this, true, value => _owner.Network.SetDcNetEnabled(value));
        DCNetServer = new(this, string.Empty);
        IspUsername = new(this, string.Empty);
        UsePhysicalVmuMemory = new(this, false);
        EnableAchievements = new(this, false);
        AchievementsHardcoreMode = new(this, false);
    }
}
