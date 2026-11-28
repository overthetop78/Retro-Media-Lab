using RetroMediaLab.Chips.Controllers.Sega;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Dreamcast;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;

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

    internal static readonly Option<bool> DynarecEnabled = new(true, value => Sh4DreamcastRuntime.Configuration.DynarecEnabled = value);
    internal static readonly Option<int> Sh4Clock = new(200, value => Sh4DreamcastRuntime.Configuration.Sh4Clock = value);
    internal static readonly Option<int> Cable = new(3, value => Sh4DreamcastRuntime.Configuration.Cable = value);
    internal static readonly Option<int> Region = new(1);
    internal static readonly Option<int> Broadcast = new(0);
    internal static readonly Option<int> Language = new(1);
    internal static readonly Option<bool> AutoLoadState = new(false);
    internal static readonly Option<bool> AutoSaveState = new(false);
    internal static readonly Option<int> SavestateSlot = new(0);
    internal static readonly Option<bool> ForceFreePlay = new(true);
    internal static readonly Option<bool> RenderToTextureBuffer = new(false, value => PvrConfiguration.RenderToTextureBuffer = value);
    internal static readonly Option<bool> TranslucentPolygonDepthMask = new(false, value => PvrConfiguration.TranslucentPolygonDepthMask = value);
    internal static readonly Option<float> ExtraDepthScale = new(1f, value => PvrConfiguration.ExtraDepthScale = value);
    internal static readonly Option<int> ScreenStretching = new(100, value => PvrConfiguration.ScreenStretching = value);
    internal static readonly Option<bool> WidescreenGameHacks = new(false);
    internal static readonly Option<bool> ThreadedRendering = new(true, value => PvrConfiguration.ThreadedRendering = value);
    internal static readonly Option<bool> VblankPacing = new(false, value => PvrConfiguration.VblankPacing = value);
    internal static readonly Option<int> PerPixelLayers = new(32, value => PvrConfiguration.PerPixelLayers = value);
    internal static readonly Option<bool> NativeDepthInterpolation = new(false, value => PvrConfiguration.NativeDepthInterpolation = value);
    internal static readonly Option<bool> EmulateFramebuffer = new(false, value => PvrConfiguration.EmulateFramebuffer = value);
    internal static readonly Option<bool> GDB = new(false);
    internal static readonly Option<bool> GDBWaitForConnection = new(false);
    internal static readonly Option<bool> UseReios = new(false);
    internal static readonly Option<bool> RamMod32MB = new(false);
    internal static readonly Option<bool> EmulateBba = new(false, value => Sh4Configuration.EmulateBba = value);
    internal static readonly Option<bool> GGPOEnable = new(false, value => DreamcastSettings.Network.GgpoEnabled = value);
    internal static readonly Option<int> MultiboardSlaves = new(1, value => MapleSettings.MultiboardSlaves = value);
    internal static readonly Option<bool> UseDCNet = new(true, value => ModemBbaNetwork.UseDcNet = value);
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
