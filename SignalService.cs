namespace IpkL4Scan;

internal static class SignalService
{
    public static void Register(SignalState signalState)
    {
        Console.CancelKeyPress += (sender, eventArgs) =>
        {
            // on Ctrl+C, only set the stop flag so the scan can finish cleanly
            signalState.IsStopRequested = true;
            eventArgs.Cancel = true;
        };
    }
}
