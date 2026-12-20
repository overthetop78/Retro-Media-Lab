using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants;
using RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Interfaces;
using Mos6502ExecutionConstants = RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Constants.Mos6502ExecutionConstants;

namespace RetroMediaLab.Emulation.Acorn.Emulators.AcornEmu.Functions;

internal static class Mos6502ExecutionFunctions
{
    internal static bool Supports(MachineConfiguration configuration)
    {
        if (SystemFunctions.IsModel(configuration))
            return SystemFunctions.Cpu(configuration) is HardwareCpu.Mos6502 or HardwareCpu.Mos6502A;
        return AtomFunctions.IsModel(configuration)
            || ElectronFunctions.IsModel(configuration)
            || MasterFunctions.IsModel(configuration)
            || configuration.Model is MachineModel.BbcMicroModelA
                or MachineModel.BbcMicroModelB or MachineModel.BbcMicroModelBPlus;
    }

    internal static bool ReadValue(string value) => value switch
    {
        EmulatorConstants.Arm26Interpreter => false,
        EmulatorConstants.Arm26Dynarec => true,
        _ => throw new ArgumentException(ErrorMessages.OptionValueInvalidFormat, nameof(value))
    };

    private static string Read(MachineConfiguration configuration)
    {
        string value = configuration.Options.GetValueOrDefault(Mos6502ExecutionConstants.Option, EmulatorConstants.Arm26Interpreter);
        _ = ReadValue(value);
        return value;
    }

    internal static void Apply(IAcornMachine machine, MachineConfiguration configuration)
    {
        if (Supports(configuration))
            machine.SetOption(Mos6502ExecutionConstants.Option, Read(configuration));
    }

    internal static IReadOnlyList<EmulationSettingsBlock> Append(
        MachineConfiguration configuration, IReadOnlyList<EmulationSettingsBlock> blocks)
    {
        if (!Supports(configuration))
            return blocks;
        var result = blocks.ToArray();
        int cpuBlock = Array.FindIndex(result, block => block.Tab == EmulationMachineTab.Cpu);
        string blockId = cpuBlock >= 0 ? result[cpuBlock].Id : Mos6502ExecutionConstants.Option;
        var field = new EmulationSettingsField(Mos6502ExecutionConstants.Option, EmulationMachineTab.Cpu, blockId,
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
