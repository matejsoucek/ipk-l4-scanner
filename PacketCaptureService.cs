using SharpPcap;

namespace IpkL4Scan;

internal static class PacketCaptureService
{
    public static bool WaitForPacket(ICaptureDevice captureDevice, string filter, int timeoutMs)
    {
        return WaitForPacket(captureDevice, filter, timeoutMs, null);
    }

    public static bool WaitForPacket(ICaptureDevice captureDevice, string filter, int timeoutMs, Action? actionAfterStart)
    {
        bool packetWasCaptured = false;
        using ManualResetEventSlim waitHandle = new ManualResetEventSlim(false);

        captureDevice.Filter = filter;

        void OnPacketArrival(object sender, PacketCapture packetCapture)
        {
            packetWasCaptured = true;
            waitHandle.Set();
        }

        captureDevice.OnPacketArrival += OnPacketArrival;

        try
        {
            captureDevice.StartCapture();
            if (actionAfterStart != null)
            {
                actionAfterStart();
            }

            waitHandle.Wait(timeoutMs);
        }
        finally
        {
            try
            {
                captureDevice.StopCapture();
            }
            catch
            {
            }

            captureDevice.OnPacketArrival -= OnPacketArrival;
        }

        return packetWasCaptured;
    }
}
