using System.Buffers.Binary;
using RetroMediaLab.Chips.Controllers.Sega.SVP;

namespace RetroMediaLab.Chips.Tests.Controllers.Sega.SVP;

public sealed class SvpDynarecTests
{
    internal static Svp Create(bool native, ushort destination, ushort opcode)
    {
        // Reset at word 0x400. Load PC with zero to enter instruction RAM.
        byte[] cartridge = new byte[0x240500];
        BinaryPrimitives.WriteUInt16LittleEndian(cartridge.AsSpan(0x800), 0x0860);
        var chip = new Svp(cartridge);
        try
        {
            chip.UseDynarec = native;
            chip.Reset();
            byte[] state = new byte[chip.ContextSize];
            chip.SaveContext(state);
            // Program PM4 for instruction RAM, store one word, then loop.
            // If word 9 becomes LD XST,imm, the host must see 0x2468.
            ReadOnlySpan<ushort> code =
            [
                0x08e0, destination, 0x08e0, 0x001c, 0x00c0, 0x08c0, opcode,
                0, 0, 0, 0x2468, 0x0860, 0
            ];
            for (int i = 0; i < code.Length; i++)
                BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(i * sizeof(ushort)), code[i]);
            chip.LoadContext(state);
            return chip;
        }
        catch
        {
            chip.Dispose();
            throw;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NextInstructionUsesTheNewWordAndKeepsTheExchange(bool native)
    {
        using var chip = Create(native, 9, 0x08b0);
        var state = new byte[chip.ContextSize];
        chip.Run(6);
        chip.SaveContext(state);
        Assert.Equal(0x08b0, BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(18)));
        Assert.Equal(0u, chip.HostReadExchange());
        chip.Run(3);
        Assert.Equal(0x2468u, chip.HostReadExchange());
        Assert.Equal(1u, chip.HostReadStatus() & 1);
        Assert.Equal(0u, chip.HostReadStatus() & 1);
        chip.LoadContext(state);
        chip.Run(3);
        Assert.Equal(0x2468u, chip.HostReadExchange());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MirroredLastRamWordDoesNotChangeTheFirstWordOrTheResetCode(bool native)
    {
        using var chip = Create(native, 0x07ff, 0x55aa);
        byte[] state = new byte[chip.ContextSize];
        for (int i = 0; i < 2; i++)
        {
            chip.Run(6);
            chip.SaveContext(state);
            Assert.Equal(0x55aa, BinaryPrimitives.ReadUInt16LittleEndian(state.AsSpan(0x7fe)));
            Assert.Equal(0x08e0, BinaryPrimitives.ReadUInt16LittleEndian(state));
            Assert.Equal(0u, chip.HostReadExchange());
            chip.Reset();
        }
    }

    [Fact]
    public void InterpretedStoreInvalidatesAnAlreadyTranslatedWord()
    {
        using var chip = Create(true, 9, 0x08b0);
        // Translation from PC zero already includes the old opcode at word 9.
        chip.Run(5);
        chip.UseDynarec = false;
        chip.Run(1);
        chip.UseDynarec = true;
        chip.Run(5);
        Assert.Equal(0x2468u, chip.HostReadExchange());
        chip.HostWriteExchange(0);
        chip.Run(9);
        Assert.Equal(0x2468u, chip.HostReadExchange());
    }

    [Fact]
    public void RestoredProgramReplacesThePreviousTranslation()
    {
        using var first = Create(true, 9, 0x08b0);
        using var second = Create(false, 9, 0x08b0);
        first.Run(11);
        Assert.Equal(0x2468u, first.HostReadExchange());
        byte[] state = new byte[second.ContextSize];
        second.SaveContext(state);
        // Keep the new opcode in RAM, then change both the store and the
        // destination to a load into X. It must no longer write the exchange.
        BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(12), 0x0810);
        BinaryPrimitives.WriteUInt16LittleEndian(state.AsSpan(18), 0x0810);
        first.LoadContext(state);
        first.Run(11);
        Assert.Equal(0u, first.HostReadExchange());
        Assert.Equal(0u, first.HostReadStatus() & 1);
    }

    [Fact]
    public void WrittenInstructionIsVisibleWithinTheSameSlice()
    {
        using var interpreted = Create(false, 9, 0x08b0);
        using var native = Create(true, 9, 0x08b0);
        byte[] expected = new byte[interpreted.ContextSize];
        byte[] actual = new byte[native.ContextSize];
        foreach (int cycles in new[] { 11, 9, 4, 5 })
        {
            interpreted.Run(cycles);
            native.Run(cycles);
            interpreted.SaveContext(expected);
            native.SaveContext(actual);
            Assert.Equal(0x2468u, native.HostReadExchange());
            Assert.Equal(expected, actual);
        }
    }
}
