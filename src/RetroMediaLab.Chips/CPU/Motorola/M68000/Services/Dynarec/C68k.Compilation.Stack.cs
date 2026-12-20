using Dynarec = RetroMediaLab.Chips.Common.Dynarec.Dynarec;
using M68000Constants = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000CompilationConstants;
using C68kConstants = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kCompilationConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private Dynarec.Value StackPointer => ReadRegister(address: true, C68kConstants.RegisterCount - 1);
        private void SetStackPointer(Dynarec.Value value) => WriteRegister(address: true, C68kConstants.RegisterCount - 1, value);
        private void SwapStacks()
        {
            Dynarec.Value saved = Load(C68kConstants.Word.UserStack);
            Store(C68kConstants.Word.UserStack, StackPointer);
            SetStackPointer(saved);
        }
        private void SwapToUserIfNeeded()
        {
            BeginIf(Equal(Load(C68kConstants.Word.Supervisor), 0));
            SwapStacks();
            EndIf();
        }
        private void PushWord(Dynarec.Value value)
        {
            Dynarec.Value address = Sub(StackPointer, U(sizeof(ushort)));
            SetStackPointer(address);
            WriteMemory(address, value, M68000Constants.WordBits);
        }
        private void PushLong(Dynarec.Value value)
        {
            SetStackPointer(Sub(StackPointer, U(sizeof(uint))));
            WriteMemory(Add(StackPointer, U(sizeof(ushort))), And(value, M68000Constants.WordMask), M68000Constants.WordBits);
            // PushLongFast rereads SP after the low-word callback.
            WriteMemory(StackPointer, Shr(value, M68000Constants.WordBits), M68000Constants.WordBits);
        }
        private Dynarec.Value PopWord()
        {
            Dynarec.Value value = ReadMemory(StackPointer, M68000Constants.WordBits);
            SetStackPointer(Add(StackPointer, U(sizeof(ushort))));
            return value;
        }
        private Dynarec.Value PopLong()
        {
            Dynarec.Value high = ReadMemory(StackPointer, M68000Constants.WordBits);
            Dynarec.Value low = ReadMemory(Add(StackPointer, U(sizeof(ushort))), M68000Constants.WordBits);
            SetStackPointer(Add(StackPointer, U(sizeof(uint))));
            return Or(Shl(high, M68000Constants.WordBits), low);
        }
    }
}
