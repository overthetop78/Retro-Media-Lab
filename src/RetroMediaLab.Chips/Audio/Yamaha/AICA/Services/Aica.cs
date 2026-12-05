namespace RetroMediaLab.Chips.Audio.Yamaha.AICA;

internal static unsafe partial class Aica
{
    internal static readonly Queue<byte> MidiSendBuffer = new();

    internal static readonly AicaTimer[] Timers = [new(), new(), new()];
}

internal static partial class AicaInterface
{
    internal static void TimeStep() => Aica.TimeStep();
}
