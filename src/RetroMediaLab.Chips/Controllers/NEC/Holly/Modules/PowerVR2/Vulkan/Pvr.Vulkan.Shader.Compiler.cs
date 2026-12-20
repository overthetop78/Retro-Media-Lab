using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Glslang.NET;
using Silk.NET.Vulkan;
using GlslangProgram = Glslang.NET.Program;

namespace RetroMediaLab.Chips.Controllers.NEC.Holly.Modules.PowerVR2.Vulkan;

internal static partial class PvrVulkanShaderCompiler
{
    [LibraryImport("glslang", EntryPoint = "glslang_initialize_process")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    private static partial int InitializeProcess();

    [LibraryImport("glslang", EntryPoint = "glslang_finalize_process")]
    [UnmanagedCallConv(CallConvs = [typeof(CallConvCdecl)])]
    private static partial void FinalizeProcess();

    internal static void Init(PvrGraphicsModule module)
    {
        lock (LifetimeGate)
        {
            if (_initCount == 0)
                module.Verify(InitializeProcess() != 0);
            _initCount++;
        }
    }

    internal static void Term()
    {
        lock (LifetimeGate)
        {
            if (_initCount > 0 && --_initCount == 0)
                FinalizeProcess();
        }
    }

    private static ShaderStage TranslateShaderStage(PvrGraphicsModule module, ShaderStageFlags stage)
    {
        switch (stage)
        {
            case ShaderStageFlags.VertexBit: return ShaderStage.Vertex;
            case ShaderStageFlags.TessellationControlBit: return ShaderStage.TessControl;
            case ShaderStageFlags.TessellationEvaluationBit: return ShaderStage.TessEvaluation;
            case ShaderStageFlags.GeometryBit: return ShaderStage.Geometry;
            case ShaderStageFlags.FragmentBit: return ShaderStage.Fragment;
            case ShaderStageFlags.ComputeBit: return ShaderStage.Compute;
            case ShaderStageFlags.RaygenBitNV: return ShaderStage.Raygen;
            case ShaderStageFlags.AnyHitBitNV: return ShaderStage.AnyHit;
            case ShaderStageFlags.ClosestHitBitNV: return ShaderStage.ClosestHit;
            case ShaderStageFlags.MissBitNV: return ShaderStage.Miss;
            case ShaderStageFlags.IntersectionBitNV: return ShaderStage.Intersect;
            case ShaderStageFlags.CallableBitNV: return ShaderStage.Callable;
            case ShaderStageFlags.TaskBitNV: return ShaderStage.Task;
            case ShaderStageFlags.MeshBitNV: return ShaderStage.Mesh;
            default:
                module.Fail("Unknown shader stage");
                return ShaderStage.Vertex;
        }
    }

    private static bool GlslToSpv(PvrGraphicsModule module, ShaderStageFlags shaderType, string glslShader, List<uint> spvShader)
    {
        ShaderStage stage = TranslateShaderStage(module, shaderType);
        const MessageType messages = MessageType.SpvRules | MessageType.VulkanRules;
        using var shader = new Shader(new CompilationInput
        {
            language = SourceType.GLSL,
            stage = stage,
            client = ClientType.Vulkan,
            clientVersion = TargetClientVersion.Vulkan_1_0,
            targetLanguage = TargetLanguage.SPV,
            targetLanguageVersion = TargetLanguageVersion.SPV_1_0,
            code = glslShader,
            entrypoint = "main",
            sourceEntrypoint = "main",
            defaultVersion = 100,
            defaultProfile = ShaderProfile.None,
            forwardCompatible = false,
            messages = messages,
            resourceLimits = ResourceLimits.DefaultResource
        });
        if (!shader.Preprocess() || !shader.Parse())
        {
            PvrRuntime.Log.Error("{0}", shader.GetInfoLog());
            PvrRuntime.Log.Error("{0}", shader.GetDebugLog());
            return false;
        }

        using var program = new GlslangProgram();
        program.AddShader(shader);
        if (!program.Link(messages))
        {
            PvrRuntime.Log.Error("{0}", shader.GetInfoLog());
            PvrRuntime.Log.Error("{0}", shader.GetDebugLog());
            return false;
        }

        if (!program.GenerateSPIRV(out uint[] spirv, stage, null))
        {
            PvrRuntime.Log.Error("{0}", program.GetSPIRVMessages());
            return false;
        }
        spvShader.AddRange(spirv);
        return true;
    }

    internal static PvrVulkanOwned<ShaderModule> Compile(PvrGraphicsModule module, PvrVulkanDevice device, ShaderStageFlags shaderStage, string shaderText)
    {
        List<uint> spirv = [];
        bool ok = GlslToSpv(module, shaderStage, shaderText, spirv);
        module.Verify(ok);
        return device.CreateShaderModuleUnique(spirv);
    }
}
