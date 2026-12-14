using System.Diagnostics;

namespace RetroMediaLab.Chips.Network.Rockwell.R6785;
public sealed partial class R6785
{
    private void WriteDownloadControl(uint data)
    {
        if (DiagnosticsEnabled)
            Debug.WriteLine($"{WriteDownloadControlMessage16}{Registers.Data[DownloadControlRegister]:x}");
        if (data is 0x4f or 0x5f)
        {
            _savedReg1b = Registers.Data[R6785Registers.ToneControlRegister];
            Registers.Data[R6785Registers.ToneControlRegister] = (byte)data;
            _statusDirty = true;
            _moduleDownload = true;
            _downloadCrc = 0;
        }
        else if (data == 0 && _moduleDownload)
        {
            Registers.SECTXB = 0xff;
            Registers.SECRXB = _downloadCrc;
            Registers.Data[R6785Registers.ToneControlRegister] = (byte)_savedReg1b;
            _statusDirty = true;
            _moduleDownload = false;
        }
    }
}
