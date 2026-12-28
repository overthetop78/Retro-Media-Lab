using System.IO;
using System.Text.Json;
using Aic010Ecc = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Ecc.Services.Aic010Ecc;
using RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Interfaces;
using Aic010SequencerConstants = RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Constants.Aic010SequencerConstants;
namespace RetroMediaLab.Chips.Controllers.Adaptec.AIC010.Modules.Sequencer.Services;

internal sealed partial class Aic010Sequencer
{
    internal byte[] SaveContext() => JsonSerializer.SerializeToUtf8Bytes(new ContextState
    {
        Version = Aic010SequencerConstants.StateVersion,
        program = program,
        stack = stack,
        state = state,
        branch = branch,
        operation = operation,
        events = events,
        incoming = incoming,
        reference = reference,
        currentNext = currentNext,
        currentControl = currentControl,
        currentCount = currentCount,
        currentData = currentData,
        bit = bit,
        remaining = remaining,
        stackCount = stackCount,
        index = index,
        sector = sector,
        input = input,
        equal = equal,
        low = low,
        eccError = eccError,
        branchActive = branchActive,
        amActive = amActive,
        carry = carry,
        eccEnabled = eccEnabled,
        writeGatePending = writeGatePending,
        resetWritePending = resetWritePending,
        waitingForReadSync = waitingForReadSync,
        clockedBufferTransfers = clockedBufferTransfers,
        bufferReadRequested = bufferReadRequested,
        bufferReadReady = bufferReadReady,
        bufferWriteRequested = bufferWriteRequested,
        bufferReadValue = bufferReadValue,
        lastBufferValue = lastBufferValue,
        ReadGate = ReadGate,
        WriteGate = WriteGate,
        NrzOutput = NrzOutput,
        OutputBitRing = OutputBitRing,
        AddressMarkOutputWindow = AddressMarkOutputWindow,
        ReadFieldCompleted = ReadFieldCompleted,
        ReadFieldEccValid = ReadFieldEccValid,
        TransferByteCount = TransferByteCount,
        FieldDataByteCount = FieldDataByteCount,
    });

    internal bool CanLoadContext(ReadOnlySpan<byte> context)
    {
        try { ParseContext(context); return true; }
        catch (Exception error) when (error is JsonException or InvalidDataException or ArgumentException) { return false; }
    }

    private ContextState ParseContext(ReadOnlySpan<byte> context)
    {
        var s = JsonSerializer.Deserialize<ContextState>(context) ?? throw new InvalidDataException();
        if (s.Version != Aic010SequencerConstants.StateVersion ||
            s.program is null || s.program.Length != program.Length ||
            s.stack is null || s.stack.Length != stack.Length) throw new InvalidDataException();
        return s;
    }

    internal void LoadContext(ReadOnlySpan<byte> context)
    {
        var s = ParseContext(context);

        s.program.CopyTo(program, 0);
        s.stack.CopyTo(stack, 0);
        state = s.state;
        branch = s.branch;
        operation = s.operation;
        events = s.events;
        incoming = s.incoming;
        reference = s.reference;
        currentNext = s.currentNext;
        currentControl = s.currentControl;
        currentCount = s.currentCount;
        currentData = s.currentData;
        bit = s.bit;
        remaining = s.remaining;
        stackCount = s.stackCount;
        index = s.index;
        sector = s.sector;
        input = s.input;
        equal = s.equal;
        low = s.low;
        eccError = s.eccError;
        branchActive = s.branchActive;
        amActive = s.amActive;
        carry = s.carry;
        eccEnabled = s.eccEnabled;
        writeGatePending = s.writeGatePending;
        resetWritePending = s.resetWritePending;
        waitingForReadSync = s.waitingForReadSync;
        clockedBufferTransfers = s.clockedBufferTransfers;
        bufferReadRequested = s.bufferReadRequested;
        bufferReadReady = s.bufferReadReady;
        bufferWriteRequested = s.bufferWriteRequested;
        bufferReadValue = s.bufferReadValue;
        lastBufferValue = s.lastBufferValue;
        ReadGate = s.ReadGate;
        WriteGate = s.WriteGate;
        NrzOutput = s.NrzOutput;
        OutputBitRing = s.OutputBitRing;
        AddressMarkOutputWindow = s.AddressMarkOutputWindow;
        ReadFieldCompleted = s.ReadFieldCompleted;
        ReadFieldEccValid = s.ReadFieldEccValid;
        TransferByteCount = s.TransferByteCount;
        FieldDataByteCount = s.FieldDataByteCount;
    }
}
