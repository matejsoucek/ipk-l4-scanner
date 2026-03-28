namespace IpkL4Scan;

internal static class SignalService
{
    public static void Register(SignalState signalState)
    {
        Console.CancelKeyPress += (sender, eventArgs) =>
        {
            // pri Ctrl+C jen nastavim stop flag, aby se scan ukoncil korektne
            signalState.IsStopRequested = true;
            eventArgs.Cancel = true;
        };
    }
}
