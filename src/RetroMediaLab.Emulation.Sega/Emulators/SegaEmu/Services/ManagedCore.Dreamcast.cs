using System.IO;
using System.Runtime.InteropServices;
using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using RetroMediaLab.MediaEngine.Images.Reading.Optical;
using SegaEmuFirmware = RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Constants.FirmwareConstants;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Services;

internal sealed partial class ManagedCore
{
    private DreamcastMachine? _dreamcast;
    private GdRomDisc? _dreamcastDisc;
    private readonly DreamcastMapleController?[] _dreamcastControllers = new DreamcastMapleController?[4];

    private bool IsDreamcast => _configuration?.Model == ModelConstants.Dreamcast;

    private static bool IsDreamcastDisc(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".gdi" or ".cue" or ".chd";

    private void StartDreamcast()
    {
        DreamcastHostStorage.Configure(_systemDirectory, _contentDirectory, _saveDirectory);
        GdRomDisc? disc = null;
        try
        {
            if (!_ejected && _diskIndex >= 0)
                disc = OpenDreamcastDisc(_disks[_diskIndex]);

            byte[] flash = ReadDreamcastFirmware(SegaEmuFirmware.DreamcastFlashRom);
            byte[] boot = ReadDreamcastFirmware(SegaEmuFirmware.DreamcastBootRom);
            DreamcastMachine machine;
            if (boot.Length != 0)
            {
                machine = new DreamcastMachine(boot, flash);
                machine.MountDisc(disc);
            }
            else if (disc is not null)
            {
                machine = DreamcastMachine.CreateWithBootstrapFirmwareAsync(disc, flash, cancellationToken: _lifetime.Token)
                    .GetAwaiter().GetResult();
            }
            else
            {
                throw new FileNotFoundException(ErrorMessages.ContentRefused(), SegaEmuFirmware.DreamcastBootRom);
            }

            DisposeDreamcast();
            for (int port = 0; port < _dreamcastControllers.Length; port++)
            {
                PeripheralCategory? controller = _configuration?.Controllers?.ElementAtOrDefault(port);
                _dreamcastControllers[port] = controller is PeripheralCategory.SegaDreamcastController ||
                    port == 0 && (controller is null or PeripheralCategory.Automatic)
                    ? new DreamcastMapleController() : null;
                machine.AttachController(port, _dreamcastControllers[port]);
            }
            _dreamcast = machine;
            _dreamcastDisc = disc;
            disc = null;
        }
        finally { disc?.Dispose(); }
    }

    private byte[] ReadDreamcastFirmware(string fileName)
    {
        string path = Path.Combine(_systemDirectory, fileName);
        return File.Exists(path) ? File.ReadAllBytes(path) : [];
    }

    private GdRomDisc OpenDreamcastDisc(string path)
    {
        if (!IsDreamcastDisc(path))
            throw new InvalidDataException(ErrorMessages.ContentRefused());
        return GdRomDisc.OpenAsync(path, _lifetime.Token).GetAwaiter().GetResult();
    }

    private void ChangeDreamcastDisc(string? path)
    {
        GdRomDisc? next = path is null ? null : OpenDreamcastDisc(path);
        GdRomDisc? previous = _dreamcastDisc;
        try
        {
            _dreamcast!.MountDisc(next);
            _dreamcastDisc = next;
            next = null;
            previous?.Dispose();
        }
        finally { next?.Dispose(); }
    }

    private void DisposeDreamcast()
    {
        try { _dreamcast?.MountDisc(null); }
        finally
        {
            _dreamcast = null;
            Array.Clear(_dreamcastControllers);
            try { _dreamcastDisc?.Dispose(); }
            finally { _dreamcastDisc = null; }
        }
    }

    private void PollDreamcastInput()
    {
        EmulationInputSnapshot input;
        lock (_inputGate) input = _pendingInput;
        for (int port = 0; port < _dreamcastControllers.Length; port++)
        {
            if (_dreamcastControllers[port] is not { } pad)
                continue;
            EmulationControllerState state = port < input.Controllers.Count
                ? input.Controllers[port] : EmulationControllerState.Empty;
            uint buttons = state.Buttons;
            pad.PressedButtons = (ushort)((buttons & 0xF8)
                | ((buttons & 1) << 2) | ((buttons & 2) << 9)
                | ((buttons & 0x100) >> 7) | (buttons & 0x200));
            pad.AnalogX = (byte)((state.LeftX - short.MinValue) >> 8);
            pad.AnalogY = (byte)((state.LeftY - short.MinValue) >> 8);
            pad.LeftTrigger = (byte)(Math.Max(0, (int)state.LeftTrigger) >> 7);
            pad.RightTrigger = (byte)(Math.Max(0, (int)state.RightTrigger) >> 7);
        }
    }

    private void PublishDreamcastVideo(DreamcastMachine machine)
    {
        var (width, height) = machine.Video.FramebufferSize;
        int pitch = width * sizeof(uint);
        byte[] pixels = new byte[checked(pitch * height)];
        machine.Video.CopyFramebuffer(MemoryMarshal.Cast<byte, uint>(pixels.AsSpan()));
        LatestVideoFrame = new(pixels, width, height, pitch, EmulationPixelFormat.Xrgb8888, 4f / 3f, _sequence, _timestamp);
    }
}
