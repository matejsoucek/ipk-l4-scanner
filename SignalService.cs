namespace IpkL4Scan;

internal static class SignalService
{
    public static void Register(SignalState signalState)
    {
        Console.CancelKeyPress += (sender, eventArgs) =>
        {
            signalState.IsStopRequested = true;
            eventArgs.Cancel = true;
        };
    }
}
