using RetroMediaLab.Emulation.Controllers.ATA.PIO.Enums;
using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    public ushort ReadCommand(int register)
    {
        ObserveImageChange();
        var drive = Current;
        if (drive.Image is null) return C.OpenBusWord;
        switch ((AtaRegister)(register & C.RegisterMask))
        {
            case AtaRegister.Data: return ReadData();
            case AtaRegister.ErrorFeatures: return drive.Error;
            case AtaRegister.SectorCount: return drive.Count;
            case AtaRegister.SectorNumber: return drive.Sector;
            case AtaRegister.CylinderLow: return drive.CylinderLow;
            case AtaRegister.CylinderHigh: return drive.CylinderHigh;
            case AtaRegister.DriveHead: return drive.Head;
            default:
                var status = drive.Status;
                drive.Interrupt = false;
                UpdateInterrupt();
                return status;
        }
    }

    public void WriteCommand(int register, ushort value)
    {
        ObserveImageChange();
        var selectedRegister = (AtaRegister)(register & C.RegisterMask);
        if (selectedRegister == AtaRegister.Data) { WriteData(value); return; }
        if (_phase != AtaPhase.Idle) return;
        if (selectedRegister == AtaRegister.DriveHead)
        {
            _unit = (value & C.DriveSelect) == 0 ? 0 : 1;
            ObserveImageChange();
            Current.Head = (byte)value;
            UpdateInterrupt();
            return;
        }
        switch (selectedRegister)
        {
            case AtaRegister.ErrorFeatures: Current.Features = (byte)value; break;
            case AtaRegister.SectorCount: Current.Count = (byte)value; break;
            case AtaRegister.SectorNumber: Current.Sector = (byte)value; break;
            case AtaRegister.CylinderLow: Current.CylinderLow = (byte)value; break;
            case AtaRegister.CylinderHigh: Current.CylinderHigh = (byte)value; break;
            case AtaRegister.StatusCommand: StartCommand((byte)value); break;
        }
    }
}
