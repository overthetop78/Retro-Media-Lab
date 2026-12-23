using RetroMediaLab.Emulation.Sega.Common.Constants;
using RetroMediaLab.Emulation.Sega.Common.Exceptions;
using System.IO;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Network.Rockwell.R6785;
using RetroMediaLab.Network.Interfaces;
using RetroMediaLab.Network.Protocols.Modem;
using RetroMediaLab.Network.Protocols.V42;
using RetroMediaLab.Network.Protocols.V8Bis;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast.Hardware.Modem;
internal sealed partial class DreamcastModem
{
    public void CaptureContext(BinaryWriter writer)
    {
        writer.Write(ContextVersion);
        _host.CaptureTimer(writer, _schedulerId);
        writer.Write(_resetRegister);
        writer.Write(_transportStarted);
        _chip.CaptureContext(writer);
        _v42.CaptureContext(writer);
        _v8bis.CaptureContext(writer);
    }

    public void RestoreContext(BinaryReader reader)
    {
        if (reader.ReadInt32() != ContextVersion)
            throw new InvalidDataException(ExceptionText.Get(CoreErrorResourceKeys.ModemInvalidContext));
        _host.RestoreTimer(reader, _schedulerId);
        _resetRegister = reader.ReadByte();
        _transportStarted = reader.ReadBoolean();
        _chip.RestoreContext(reader);
        _v42.RestoreContext(reader);
        _v8bis.RestoreContext(reader);
        SetLineState(_transportStarted);
    }
}
