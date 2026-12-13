namespace RetroMediaLab.Infrastructure.Hardware.Input.Windows;

internal static partial class WindowsInputAcquisition
{
    private static Action<Action>? _rawControllerDispatcher;

    internal static void ConfigureDispatcher(
        Action<Action> dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        Volatile.Write(
            ref _rawControllerDispatcher,
            dispatcher);
    }

    private static void InvokeRawController(Action action)
    {
        var dispatcher = Volatile.Read(
            ref _rawControllerDispatcher);

        if (dispatcher is null)
        {
            action();
            return;
        }

        dispatcher(action);
    }
}
