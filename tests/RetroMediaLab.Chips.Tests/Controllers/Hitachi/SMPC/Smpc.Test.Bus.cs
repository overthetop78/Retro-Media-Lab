using RetroMediaLab.Chips.Controllers.Hitachi.SMPC;

namespace RetroMediaLab.Chips.Tests.Controllers.Hitachi.SMPC;

internal sealed class SmpcTestBus : ISmpcBus
{
    internal readonly List<string> Signals = [];
    internal Action? Interrupt;
    internal readonly List<(int Port, int Length)> Reads = [];
    public SmpcPortData Port1 { get; } = new();
    public SmpcPortData Port2 { get; } = new();
    public void SetMasterCpuRunning(bool running) => Signals.Add("master-on");
    public void SetSecondaryCpuRunning(bool running) => Signals.Add(running ? "slave-on" : "slave-off");
    public void SetSoundCpuRunning(bool running) => Signals.Add(running ? "sound-on" : "sound-off");
    public void SetCdBlockRunning(bool running) => Signals.Add(running ? "cd-on" : "cd-off");
    public void RequestSystemReset() => Signals.Add("system-reset");
    public void RequestClockChange(bool highDotClock) => Signals.Add(highDotClock ? "clock-1" : "clock-0");
    public void RequestMasterNmi() => Signals.Add("nmi");
    public void RequestSystemManagerInterrupt() { Signals.Add("intback"); Interrupt?.Invoke(); }
    public void ReadPeripheralPort(int port, Span<byte> destination, out int length)
    {
        var source = port == 0 ? Port1 : Port2;
        length = Math.Clamp(source.Size, 0, Math.Min(source.Data.Length, destination.Length));
        Reads.Add((port, destination.Length));
        source.Data.AsSpan(0, length).CopyTo(destination);
    }

    public void CompletePeripheralCollection() => Signals.Add("latched");

    internal Smpc Create() => new(this, SmpcRegion.Europe, new DateTime(2024, 2, 28, 23, 59, 59));
    internal static byte Output(Smpc chip, int index) => chip.ReadByte((uint)(0x21 + index * 2));
    internal static void Issue(Smpc chip, SmpcCommand command, int elapsed)
    {
        chip.WriteByte(0x1F, (byte)command);
        chip.Execute(elapsed);
    }
    internal static void Status(Smpc chip)
    {
        chip.WriteByte(1, 1);
        chip.WriteByte(3, 0);
        Issue(chip, SmpcCommand.Intback, 300);
    }
}
