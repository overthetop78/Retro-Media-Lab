using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using System.Runtime.ExceptionServices;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;

internal sealed partial class DreamcastEmulator
{
    internal void UnloadGame()
    {
        Exception? failure = null;
        try
        {
            Stop();
        }
        catch (Exception error)
        {
            _state = State.Error;
            failure = error;
        }
        finally
        {
            if (_state is State.Loaded or State.Error)
            {
                Release(ref failure, HostStorage.SaveRtc);
                Release(ref failure, () => Reset(true));
                Release(ref failure, DetachSerialPeripherals);
                Release(ref failure, () => Maple.DestroyDevices(true));
                Release(ref failure, DiscSession.Unload);
                Release(ref failure, Holly.GraphicsTerminateCustomTextures);
                Release(ref failure, Settings.Content.Reset);
                Sh4.Platform.System = Sh4PlatformSystem.Dreamcast;
                _state = State.Init;
                Release(ref failure, Options.Reset);
                Release(ref failure, () => Options.SetPerGameMode(false));
                Release(ref failure, () => Events.Broadcast(DreamcastEvent.Terminate));
            }
        }
        if (failure is not null)
            ExceptionDispatchInfo.Throw(failure);
    }
}
