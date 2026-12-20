using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using Motorola6809ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Motorola6809ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

internal static class Motorola6809ExecutionFunctions
{
    internal static bool Supports(MachineConfiguration configuration)
        => SystemFunctions.IsModel(configuration)
            && SystemFunctions.Cpu(configuration) == HardwareCpu.Motorola6809;

    private static string Read(MachineConfiguration configuration)
    {
        string value = configuration.Options.GetValueOrDefault(Motorola6809ExecutionConstants.Option, EmulatorConstants.Arm26Interpreter);
        _ = Mos6502ExecutionFunctions.ReadValue(value);
        return value;
    }

    internal static void Apply(IAcornMachine machine, MachineConfiguration configuration)
    {
        if (Supports(configuration)) machine.SetOption(Motorola6809ExecutionConstants.Option, Read(configuration));
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Append(
        MachineConfiguration configuration, IReadOnlyList<EmulationSettingsBlock> blocks)
    {
        if (!Supports(configuration)) return blocks;
        var result = blocks.ToArray();
        int cpuBlock = Array.FindIndex(result, block => block.Tab == EmulationMachineTab.Cpu);
        string blockId = cpuBlock >= 0 ? result[cpuBlock].Id : Motorola6809ExecutionConstants.Option;
        var field = new EmulationSettingsField(Motorola6809ExecutionConstants.Option, EmulationMachineTab.Cpu, blockId,
            EmulatorConstants.Arm26ExecutionResource, EmulationSettingsEditor.Selection,
            Read(configuration),
            [new(EmulatorConstants.Arm26Interpreter, EmulatorConstants.Arm26InterpreterResource),
             new(EmulatorConstants.Arm26Dynarec, EmulatorConstants.Arm26DynarecResource)],
            RequiresRestart: true);
        if (cpuBlock < 0)
            return [new(blockId, EmulationMachineTab.Cpu, SettingsConstants.ResourceCpu, [field]), .. blocks];
        result[cpuBlock] = result[cpuBlock] with { Fields = [.. result[cpuBlock].Fields, field] };
        return result;
    }
}
