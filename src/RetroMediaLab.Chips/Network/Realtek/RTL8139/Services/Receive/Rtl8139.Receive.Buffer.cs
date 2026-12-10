namespace RetroMediaLab.Chips.Network.Realtek.RTL8139;

public sealed partial class Rtl8139
{
    private static void WriteReceiveBuffer(Rtl8139State state, ReadOnlySpan<byte> buffer)
    {
        uint size = (uint)buffer.Length;
        if (state.RxBufAddr + size > state.RxBufferSize)
        {
            uint wrapped = Mod2(state.RxBufAddr + size, state.RxBufferSize);
            if (wrapped != 0 && !(state.RxBufferSize < 65536 && RxWrap(state)))
            {
                Log($"rx packet wrapped in buffer at {size - wrapped}");
                if (size > wrapped)
                    state.Bus.WriteDma(state.RxBuf + state.RxBufAddr, buffer[..(int)(size - wrapped)]);
                state.RxBufAddr = 0;
                state.Bus.WriteDma(state.RxBuf, buffer.Slice((int)(size - wrapped), (int)wrapped));
                state.RxBufAddr = wrapped;
                return;
            }
        }
        state.Bus.WriteDma(state.RxBuf + state.RxBufAddr, buffer);
        state.RxBufAddr += size;
    }

    private static void WriteRxBufferPointer(Rtl8139State state, uint value)
    {
        Log($"RxBufPtr write val=0x{value:x4}");
        state.RxBufPtr = Mod2(value + 0x10, state.RxBufferSize);
        Log($"CAPR write: rx buffer length {state.RxBufferSize} head 0x{state.RxBufAddr:x4} read 0x{state.RxBufPtr:x4}");
    }

    private static uint ReadRxBufferPointer(Rtl8139State state)
    {
        uint result = unchecked(state.RxBufPtr - 0x10);
        Log($"RxBufPtr read val=0x{result:x4}");
        return result;
    }

    private static uint ReadRxBufferAddress(Rtl8139State state)
    {
        Log($"RxBufAddr read val=0x{state.RxBufAddr:x4}");
        return state.RxBufAddr;
    }

    private static void WriteRxBuffer(Rtl8139State state, uint value)
    {
        Log($"RxBuf write val=0x{value:x8}");
        state.RxBuf = value;
    }

    private static uint ReadRxBuffer(Rtl8139State state)
    {
        Log($"RxBuf read val=0x{state.RxBuf:x8}");
        return state.RxBuf;
    }
}
