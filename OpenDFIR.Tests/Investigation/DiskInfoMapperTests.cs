using OpenDFIR.Investigation.Enums;
using OpenDFIR.Investigation.Windows;

namespace OpenDFIR.Tests.Investigation;

public sealed class DiskInfoMapperTests
{
    [Theory]
    [InlineData(7, DiskBusType.Usb)]
    [InlineData(11, DiskBusType.Sata)]
    [InlineData(16, DiskBusType.StorageSpaces)]
    [InlineData(17, DiskBusType.Nvme)]
    public void MapBusType_ReturnsExpectedValue(
        ushort rawValue,
        DiskBusType expected)
    {
        DiskBusType result =
            DiskInfoMapper.MapBusType(rawValue);

        Assert.Equal(expected, result);
    }
}
