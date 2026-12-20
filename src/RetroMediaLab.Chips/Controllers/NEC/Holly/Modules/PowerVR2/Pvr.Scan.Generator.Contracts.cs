using System.IO;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal sealed unsafe partial class PvrScanGenerator
{
    internal partial bool Init();

    internal partial void Term();

    internal partial void Reset(bool hard);

    internal partial void Serialize(BinaryWriter writer);

    internal partial void Deserialize(BinaryReader reader, int version);

    internal partial void CalculateSync();

    internal partial void ReadLightgunPosition(int x, int y);

    internal partial void ScheduleRenderDone(TaContext? context);

    internal partial void Reschedule();
}
