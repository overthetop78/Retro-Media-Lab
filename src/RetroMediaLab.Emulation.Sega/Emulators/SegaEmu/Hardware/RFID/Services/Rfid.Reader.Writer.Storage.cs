using RetroMediaLab.Chips.Controllers.Sega.Maple;
using RetroMediaLab.Chips.CPU.Hitachi.SH4;
using RetroMediaLab.Chips.Video.NEC.PowerVr2;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.JVS;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple;
using RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Machines.Dreamcast;
using static RetroMediaLab.Chips.Controllers.Sega.Maple.MapleProtocol;
using static RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.Maple.MapleDevices;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Text;

namespace RetroMediaLab.Emulation.Sega.Emulators.SegaEmu.Hardware.RFID;

internal sealed unsafe partial class MapleRfidReaderWriterImpl
{

    private string GetCardPath()
    {
        int player = MapleSettings.GgpoEnabled && !MapleSettings.ActAsServer ? 1 : PlayerNumber + 1;
        return MapleHostStorage.GetArcadeFlashPath() + "-p" + player + ".card";
    }


    [System.Runtime.InteropServices.DllImport("ucrtbase.dll", EntryPoint = "rand", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private static extern int Rand();


    [System.Runtime.InteropServices.DllImport("ucrtbase.dll", EntryPoint = "srand", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private static extern void Srand(uint seed);


    private void LoadCard()
    {
        if (_transientData)
            return;
        string path = GetCardPath();
        FileStream? stream = null;
        try { stream = File.OpenRead(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        if (stream is null)
        {
            string game = MapleSettings.Content.GameId;
            if (game.StartsWith("MKG TKOB", StringComparison.Ordinal))
            {
                MushikingChipData.CopyTo(_cardData, 0);
                for (int i = 0; i < 8; i++)
                    _cardData[i] = (byte)(Rand() & 0xff);
                uint mask = game is "MKG TKOB 2 JPN VER2.001-" or "MKG TKOB 4 JPN VER2.000-" ? 0x40u : 0u;
                _cardData[4] &= 0x3f;
                _cardData[4] |= (byte)mask;
                uint serial = ((uint)_cardData[4] << 24) | ((uint)_cardData[5] << 16) | ((uint)_cardData[6] << 8) | _cardData[7];
                uint key = ~serial;
                key = ((key >> 4) & 0x0f0f0f0f) | ((key << 4) & 0xf0f0f0f0);
                _cardData[8] = (byte)(key >> 24);
                _cardData[9] = (byte)(key >> 16);
                _cardData[10] = (byte)(key >> 8);
                _cardData[11] = (byte)key;
            }
            else
            {
                Vf4CardData.CopyTo(_cardData, 0);
                Srand((uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                _cardData[2] = (byte)(Rand() & 0xff);
                _cardData[4] = (byte)(Rand() & 0xff);
                _cardData[5] = (byte)(Rand() & 0xff);
                _cardData[6] = (byte)(Rand() & 0xff);
                _cardData[7] = (byte)(Rand() & 0xff);
            }
            Debug.WriteLine($"Card P{PlayerNumber + 1} initialized");
        }
        else
        {
            using (stream)
            {
                Debug.WriteLine($"Loading card file from {path}");
                int count = 0;
                try
                {
                    count = stream.ReadAtLeast(_cardData, _cardData.Length, false);
                }
                catch (IOException)
                {
                }
                if (count != _cardData.Length)
                    Trace.TraceWarning($"Truncated or empty card file: {path}");
            }
        }
    }


    private void SaveCard()
    {
        if (_transientData)
            return;
        string path = GetCardPath();
        FileStream stream;
        try { stream = File.Create(path); }
        catch (IOException error)
        {
            Trace.TraceWarning($"Can't create card file {path}: errno {error.HResult}");
            return;
        }
        catch (UnauthorizedAccessException error)
        {
            Trace.TraceWarning($"Can't create card file {path}: errno {error.HResult}");
            return;
        }
        using (stream)
        {
            Debug.WriteLine($"Saving card file to {path}");
            try { stream.Write(_cardData); }
            catch (IOException) { Trace.TraceWarning($"Truncated write to file: {path}"); }
        }
    }

}
