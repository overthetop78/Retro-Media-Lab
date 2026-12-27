
namespace RetroMediaLab.Chips.Common.Multithreading;

public sealed partial class ExecutionGroup
{
    public ref struct Session
    {
        private Registration? _registration;
        private readonly ulong _epoch;
        internal Session(Registration registration, ulong epoch)
            => (_registration, _epoch) = (registration, epoch);
        public void Dispose()
        {
            Registration? registration = _registration;
            if (registration is null) return;
            registration.Leave(_epoch);
            _registration = null;
        }
    }
}
