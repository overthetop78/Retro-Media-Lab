using System.Runtime.CompilerServices;

namespace RetroMediaLab.Chips.Controllers.Hitachi.YGR.YGR019A;

public sealed partial class Ygr019a
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void UpdateHostInterrupt()
    {
        setHostInterruptLine((_hirq & _hirqMask) != 0);
    }

    public void SynchronizeHostInterrupt()
    {
        UpdateHostInterrupt();
    }
}
