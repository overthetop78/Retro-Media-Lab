using System;
using System.Runtime.InteropServices;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed partial class NativeRuntime
    {
        private struct ExecutionReferences : IDisposable
        {
            private SafeHandle? _state;
            private SafeHandle? _service;
            private bool _stateReference;
            private bool _serviceReference;

            internal static ExecutionReferences Acquire(
                SafeHandle state, SafeHandle? serviceOwner)
            {
                var references = new ExecutionReferences
                {
                    _state = state,
                    _service = serviceOwner
                };
                try
                {
                    state.DangerousAddRef(ref references._stateReference);
                    if (state.IsInvalid) throw Errors.Create(ErrorCode.State);
                    if (serviceOwner is not null)
                    {
                        serviceOwner.DangerousAddRef(ref references._serviceReference);
                        if (serviceOwner.IsInvalid) throw Errors.Create(ErrorCode.Service);
                    }
                    return references;
                }
                catch
                {
                    references.Dispose();
                    throw;
                }
            }

            internal bool Matches(SafeHandle state, SafeHandle? serviceOwner)
                => ReferenceEquals(_state, state) && ReferenceEquals(_service, serviceOwner);

            public void Dispose()
            {
                SafeHandle? state = _state;
                SafeHandle? service = _service;
                bool releaseState = _stateReference;
                bool releaseService = _serviceReference;
                _state = null;
                _service = null;
                _stateReference = false;
                _serviceReference = false;
                try
                {
                    if (releaseService) service!.DangerousRelease();
                }
                finally
                {
                    if (releaseState) state!.DangerousRelease();
                }
            }
        }
    }
}
