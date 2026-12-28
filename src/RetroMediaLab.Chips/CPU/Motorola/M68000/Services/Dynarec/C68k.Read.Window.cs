namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    internal Func<M68000ReadWindow?>? ReadWindowProvider { get; set; }
}
