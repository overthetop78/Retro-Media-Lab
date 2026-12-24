using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;

namespace RetroMediaLab.Chips.Audio.Yamaha.AICA.Modules.ARM.ARM7DI;

internal sealed unsafe partial class Arm7Di
{
    private sealed partial class PortableInstructionEmitter
    {
        private readonly Dynarec.RegionBuilder _b;
        private readonly Dynarec.TranslationLocation _key;
        private uint _opcode;
        private readonly uint[] _opcodes;
        private readonly uint _ramMask;
        private int _instructionExit;
        private readonly int _entry;
        private readonly Stack<int> _joins = new();
        private bool _ended;
    }
}
