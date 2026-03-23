using SharpPcap;

namespace IpkL4Scan;

internal static class CaptureDeviceService
{
    public static ICaptureDevice GetDevice(string interfaceName)
    {
        CaptureDeviceList devices = CaptureDeviceList.Instance;

        for (int i = 0; i < devices.Count; i++)
        {
            ICaptureDevice device = devices[i];
            string deviceName = device.Name;
            string deviceDescription = "";

            if (device.Description != null)
            {
                deviceDescription = device.Description;
            }

            if (deviceName.Contains(interfaceName, StringComparison.Ordinal))
            {
                return device;
            }

            if (deviceDescription.Contains(interfaceName, StringComparison.Ordinal))
            {
                return device;
            }
        }

        throw new InvalidOperationException("Nepovedlo se najit capture zarizeni pro rozhrani");
    }

    public static ICaptureDevice OpenDevice(string interfaceName)
    {
        ICaptureDevice device = GetDevice(interfaceName);
        device.Open();
        return device;
    }
}
