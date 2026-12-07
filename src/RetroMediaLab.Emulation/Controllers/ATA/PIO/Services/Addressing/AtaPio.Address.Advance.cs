using C = RetroMediaLab.Emulation.Controllers.ATA.PIO.Constants.AtaConstants;

namespace RetroMediaLab.Emulation.Controllers.ATA.PIO.Services;

public sealed partial class AtaPio
{
    private void AdvanceAddress()
    {
        if ((Current.Head & C.LbaMode) != 0)
        {
            var block = LbaAddress();
            block++;
            _addressWrapped = block >= C.MaximumSectors;
            Current.Sector = (byte)block;
            Current.CylinderLow = (byte)(block >> C.LbaCylinderLowShift);
            Current.CylinderHigh = (byte)(block >> C.LbaCylinderHighShift);
            Current.Head = (byte)((Current.Head & ~C.HeadMask) | ((int)(block >> C.LbaHeadShift) & C.HeadMask));
            return;
        }
        if (Current.Sector < Current.Sectors) { Current.Sector++; return; }
        Current.Sector = 1;
        var head = (Current.Head & C.HeadMask) + 1;
        if (head < Current.Heads) Current.Head = (byte)((Current.Head & ~C.HeadMask) | head);
        else
        {
            Current.Head &= unchecked((byte)~C.HeadMask);
            var cylinder = (Current.CylinderLow | Current.CylinderHigh << C.ByteBits) + 1;
            _addressWrapped = cylinder > C.MaximumCylinders;
            Current.CylinderLow = (byte)cylinder;
            Current.CylinderHigh = (byte)(cylinder >> C.ByteBits);
        }
    }
}
