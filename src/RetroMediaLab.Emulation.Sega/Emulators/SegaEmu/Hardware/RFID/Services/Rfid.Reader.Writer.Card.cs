using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Controllers.NEC.Holly;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{

    internal void InsertCard()
    {
        if (!_cardInserted)
        {
            _cardInserted = true;
            LoadCard();
        }
        else if (!_cardLocked)
        {
            _cardInserted = false;
            if (!_transientData)
                Array.Clear(_cardData);
        }
    }


    internal ReadOnlyMemory<byte> GetCardData()
    {
        LoadCard();
        return _cardData;
    }


    internal void SetCardData(ReadOnlySpan<byte> data)
    {
        data[.._cardData.Length].CopyTo(_cardData);
        _transientData = true;
    }

}
