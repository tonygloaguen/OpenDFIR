using OpenDFIR.Investigation.Enums;
using OpenDFIR.Investigation.Models;

namespace OpenDFIR.Tests.Investigation;

public sealed class PhysicalDiskTests
{
    [Fact]
    public void IsUsb_IsTrue_WhenBusTypeIsUsb()
    {
        var disk = new PhysicalDisk
        {
            Number = 1,
            FriendlyName = "Buffalo USB",
            BusType = DiskBusType.Usb
        };

        Assert.True(disk.IsUsb);
    }

    [Fact]
    public void IsUsb_IsFalse_WhenBusTypeIsNvme()
    {
        var disk = new PhysicalDisk
        {
            Number = 0,
            FriendlyName = "Internal NVMe",
            BusType = DiskBusType.Nvme
        };

        Assert.False(disk.IsUsb);
    }

    [Fact]
    public void SizeGigabytes_ConvertsBytes()
    {
        var disk = new PhysicalDisk
        {
            Number = 0,
            SizeBytes = 1_073_741_824
        };

        Assert.Equal(1d, disk.SizeGigabytes);
    }
}
