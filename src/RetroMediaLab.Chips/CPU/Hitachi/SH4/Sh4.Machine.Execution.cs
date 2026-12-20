namespace RetroMediaLab.Chips.CPU.Hitachi.SH4;

public sealed partial class Sh4Machine
{
    public Sh4Execution CreateInterpreter() =>
        new(Sh4Executor.GetSh4Interpreter(Runtime.AddressSpace, Runtime.Debugger));

    public Sh4Execution CreateRecompiler() =>
        new(Sh4Executor.GetSh4Recompiler(Runtime.AddressSpace, Runtime.Debugger));

    public Sh4FirmwareContext FirmwareContext => new(Runtime.Context);

    public void BindMachine(
        Action<ushort> writeBoardId, Func<ushort> readBoardId, Func<Sh4Execution> execution,
        Func<bool> readMuteAudio, Func<bool> readFastForward, Action requestReset,
        Func<bool> restartCpu, Action exit, Action<Sh4FirmwareTrapContext, uint> firmwareTrap)
    {
        Runtime.BindMachine(writeBoardId, readBoardId, () => execution().Executor,
            readMuteAudio, readFastForward, requestReset, restartCpu, exit,
            (context, opcode) => firmwareTrap(new Sh4FirmwareTrapContext(context), opcode));
    }
}
