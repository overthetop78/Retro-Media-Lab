using J = RetroMediaLab.Chips.Common.Dynarec.Jit;
using C = RetroMediaLab.Chips.CPU.Motorola.M68000.Common.M68000IrConstants;
using N = RetroMediaLab.Chips.CPU.Motorola.M68000.C68kJitConstants;

namespace RetroMediaLab.Chips.CPU.Motorola.M68000;

internal sealed partial class C68k
{
    private sealed partial class PortableInstructionEmitter
    {
        private J.Value StackPointer => ReadRegister(address: true, N.RegisterCount - 1);
        private void SetStackPointer(J.Value value) => WriteRegister(address: true, N.RegisterCount - 1, value);
        private void SwapStacks()
        {
            J.Value saved = Load(N.Word.UserStack);
            Store(N.Word.UserStack, StackPointer);
            SetStackPointer(saved);
        }
        private void SwapToUserIfNeeded()
        {
            _b.BeginIf(Equal(Load(N.Word.Supervisor), 0));
            SwapStacks();
            _b.EndIf();
        }
        private void PushWord(J.Value value)
        {
            J.Value address = Sub(StackPointer, U(sizeof(ushort)));
            SetStackPointer(address);
            WriteMemory(address, value, C.WordBits);
        }
        private void PushLong(J.Value value)
        {
            SetStackPointer(Sub(StackPointer, U(sizeof(uint))));
            WriteMemory(Add(StackPointer, U(sizeof(ushort))), And(value, C.WordMask), C.WordBits);
            // PushLongFast rereads SP after the low-word callback.
            WriteMemory(StackPointer, Shr(value, C.WordBits), C.WordBits);
        }
        private J.Value PopWord()
        {
            J.Value value = ReadMemory(StackPointer, C.WordBits);
            SetStackPointer(Add(StackPointer, U(sizeof(ushort))));
            return value;
        }
        private J.Value PopLong()
        {
            J.Value high = ReadMemory(StackPointer, C.WordBits);
            J.Value low = ReadMemory(Add(StackPointer, U(sizeof(ushort))), C.WordBits);
            SetStackPointer(Add(StackPointer, U(sizeof(uint))));
            return Or(Shl(high, C.WordBits), low);
        }
    }
}
