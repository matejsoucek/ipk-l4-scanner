using System.Runtime.InteropServices;

namespace IpkL4Scan;

internal static class SignalService
{
    private static readonly List<IDisposable> Registrations = new List<IDisposable>();

    public static void Register(SignalState signalState)
    {
        Console.CancelKeyPress += (sender, eventArgs) =>
        {
            // on Ctrl+C, only set the stop flag so the scan can finish cleanly
            signalState.IsStopRequested = true;
            eventArgs.Cancel = true;
        };

        if (!OperatingSystem.IsWindows())
        {
            Registrations.Add(PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
            {
                signalState.IsStopRequested = true;
                context.Cancel = true;
            }));

            Registrations.Add(PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
            {
                signalState.IsStopRequested = true;
                context.Cancel = true;
            }));
        }
    }
}
