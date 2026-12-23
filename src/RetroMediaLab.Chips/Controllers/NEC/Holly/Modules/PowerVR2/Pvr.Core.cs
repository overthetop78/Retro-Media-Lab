using System.IO;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2;

internal static partial class PvrCore
{

    internal static partial void Reset(PvrYuvDecoder yuv, bool hard)
    {
        yuv.Module.Registers.Reset(hard);
        yuv.Module.ScanGenerator.Reset(hard);
        if (hard)
            yuv.Module.Renderer.Reset();
        yuv.Module.Contexts.TerminateContexts();
        yuv.Module.Geometry.ForPlatform?.Reset(hard);
        if (hard)
        {
            yuv.Module.Parser.ParseReset();
            yuv.Reset();
            yuv.Module.Contexts.RenderPass = 0;
        }
    }

    internal static partial void Init(PvrGraphicsModule module)
    {
        module.ScanGenerator.Init();
        module.Geometry.ForPlatform?.Init();
    }

    internal static partial void Term(PvrGraphicsModule module)
    {
        module.Contexts.TerminateContexts();
        module.ScanGenerator.Term();
        module.Geometry.Device?.Term();
    }

    internal static partial void Serialize(PvrYuvDecoder yuv, BinaryWriter writer, bool rollback, bool dryRun)
    {
        yuv.Serialize(writer);

        writer.Write(yuv.Module.Registers.RegisterBytes);

        yuv.Module.ScanGenerator.Serialize(writer);
        yuv.Module.Renderer.Serialize(writer);

        writer.Write(yuv.Module.Contexts.CurrentState);
        writer.Write(yuv.Module.Contexts.CurrentList);
        writer.Write(yuv.Module.Contexts.RenderPass);

        yuv.Module.Contexts.SerializeTaContext(writer, dryRun);

        if (!rollback)
            yuv.Module.VideoRam.Serialize(writer);
        yuv.Module.Geometry.ForPlatform?.Serialize(writer, rollback);
    }

    internal static partial void Deserialize(PvrYuvDecoder yuv, BinaryReader reader, bool rollback)
    {
        yuv.Deserialize(reader);

        reader.BaseStream.ReadExactly(yuv.Module.Registers.RegisterBytes);
        yuv.Module.Renderer.UpdateFogTable();

        yuv.Module.ScanGenerator.Deserialize(reader);

        yuv.Module.Renderer.Deserialize(reader);

        yuv.Module.Contexts.CurrentState = reader.ReadByte();
        yuv.Module.Contexts.CurrentList = reader.ReadUInt32();
        yuv.Module.Contexts.RenderPass = reader.ReadUInt32();
        yuv.Module.Contexts.DeserializeTaContext(reader);

        if (!rollback)
            yuv.Module.VideoRam.Deserialize(reader);
        yuv.Module.Geometry.ForPlatform?.Deserialize(reader, rollback);
        yuv.Module.Registers.PalNeedsUpdate = true;
    }
}
