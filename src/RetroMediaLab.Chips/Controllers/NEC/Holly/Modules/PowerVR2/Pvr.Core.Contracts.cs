using System.IO;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static partial class PvrCore
{
    internal static partial void Init(PvrGraphicsModule module);

    internal static partial void Term(PvrGraphicsModule module);

    internal static partial void Reset(PvrYuvDecoder yuv, bool hard);

    internal static partial void Serialize(PvrYuvDecoder yuv, BinaryWriter writer, bool rollback, bool dryRun = false);

    internal static partial void Deserialize(PvrYuvDecoder yuv, BinaryReader reader, int version, bool rollback);
}
