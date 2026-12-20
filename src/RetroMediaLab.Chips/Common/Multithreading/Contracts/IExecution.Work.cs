using System;
using System.Threading;

namespace RetroMediaLab.Chips.Common.Multithreading;

public interface IExecutionWork : IExecutionParticipant, IDisposable
{
    // Execute at most budget units. Units are defined by the work implementation.
    ExecutionWorkResult Execute(ulong budget, CancellationToken cancellationToken = default);
}
