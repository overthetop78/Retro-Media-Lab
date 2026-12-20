using RetroMediaLab.Emulation.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

internal static class CoprocessorThreadingFunctions
{
    private static bool Supports(MachineConfiguration configuration)
        => MasterFunctions.IsModel(configuration) &&
            MasterFunctions.CoprocessorCpu(configuration) is HardwareCpu.Gte65C102 or HardwareCpu.Intel80186;

    private static string Read(MachineConfiguration configuration)
    {
        string value = configuration.Options.GetValueOrDefault(
            CoprocessorThreadingConstants.Option, EmulationSettingConstants.Disabled);
        if (value is not (EmulationSettingConstants.Enabled or EmulationSettingConstants.Disabled))
            throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(configuration));
        return value;
    }

    internal static void Apply(IAcornMachine machine, MachineConfiguration configuration)
    {
        if (Supports(configuration)) machine.SetOption(CoprocessorThreadingConstants.Option, Read(configuration));
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Append(
        MachineConfiguration configuration, IReadOnlyList<EmulationSettingsBlock> blocks)
    {
        if (!Supports(configuration)) return blocks;
        var result = blocks.ToArray();
        int cpuBlock = Array.FindIndex(result, block => block.Tab == EmulationMachineTab.Cpu);
        string blockId = cpuBlock >= 0 ? result[cpuBlock].Id : CoprocessorThreadingConstants.Option;
        var field = new EmulationSettingsField(CoprocessorThreadingConstants.Option,
            EmulationMachineTab.Cpu, blockId, CoprocessorThreadingConstants.Label,
            EmulationSettingsEditor.Toggle, Read(configuration),
            EnabledValue: EmulationSettingConstants.Enabled, DisabledValue: EmulationSettingConstants.Disabled,
            RequiresRestart: true);
        if (cpuBlock < 0)
            return [new(blockId, EmulationMachineTab.Cpu, SettingsConstants.ResourceCpu, [field]), .. blocks];
        result[cpuBlock] = result[cpuBlock] with { Fields = [.. result[cpuBlock].Fields, field] };
        return result;
    }
}
