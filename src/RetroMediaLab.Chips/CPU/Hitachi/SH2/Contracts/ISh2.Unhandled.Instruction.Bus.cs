namespace RetroMediaLab.Chips.CPU.Hitachi.SH2.Contracts;

/// <summary>Optional interception after decoding an unimplemented instruction.</summary>
public interface ISh2UnhandledInstructionBus
{
    /// <summary>
    /// Called on the CPU owner, outside a delay slot, before an illegal-instruction
    /// exception. On success the handler publishes the resume PC through the chip API.
    /// Returning false preserves the hardware exception. No instruction is fetched again.
    /// </summary>
    bool TryHandleUnhandledInstruction(uint instructionAddress);
}
