using System;

namespace RetroMediaLab.Chips.Common.Dynarec;

internal static partial class Dynarec
{
    internal sealed class ServiceCallSite
    {
        private readonly Value[] _arguments;
        internal int Service { get; }
        internal int FaultExitMap { get; }
        internal int SuccessExitMap { get; }
        internal ReadOnlySpan<Value> Arguments => _arguments;

        private ServiceCallSite(ServiceCallSite source, int successExitMap)
        {
            if (successExitMap < 0) throw Errors.Create(ErrorCode.Service);
            Service = source.Service;
            FaultExitMap = source.FaultExitMap;
            SuccessExitMap = successExitMap;
            _arguments = source._arguments;
        }

        internal ServiceCallSite WithSuccessExit(int successExitMap) => new(this, successExitMap);

        internal ServiceCallSite(int service, ReadOnlySpan<Value> arguments,
            int faultExitMap, int successExitMap)
        {
            if (service < 0 || faultExitMap < 0 || successExitMap < Limits.NoIndex)
                throw Errors.Create(ErrorCode.Service);
            Service = service;
            FaultExitMap = faultExitMap;
            SuccessExitMap = successExitMap;
            _arguments = arguments.ToArray();
        }
    }
}
