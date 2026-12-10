using System;
using Reloaded.Messaging.Messages;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class HeaderBoundsTests
{
    [Fact]
    public void EveryPublicByteSlotCanBeReadAndCleared()
    {
        var dispatcher = new MessageDispatcher<int>();
        for (var type = 0; type <= byte.MaxValue; type++)
        {
            Assert.Null(dispatcher.GetHandlerForType((byte)type));
            dispatcher.RemoveHandler((byte)type);
        }
    }

    [Fact]
    public void EmptyHeaderIsRejected()
    {
        Assert.Throws<ArgumentException>(() => HeaderReader.ReadHeader(Array.Empty<byte>(), out _, out _, out _));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void IncompleteCompressionHeaderIsRejected(int length)
    {
        var bytes = new byte[length];
        bytes[0] = HeaderReader.CompressionFlag;
        Assert.Throws<ArgumentException>(() => HeaderReader.ReadHeader(bytes, out _, out _, out _));
    }

    [Fact]
    public void NegativeDeclaredSizeIsRejected()
    {
        var bytes = new byte[] { HeaderReader.CompressionFlag, 255, 255, 255, 255 };
        Assert.Throws<ArgumentException>(() => HeaderReader.ReadHeader(bytes, out _, out _, out _));
    }

    [Fact]
    public void AllWireTypesRetainTheirCompressionIndependentIdentity()
    {
        for (var type = 0; type <= sbyte.MaxValue; type++)
        {
            HeaderReader.ReadHeader(new[] { (byte)type }, out var plainType, out var plainSize, out var plainHeader);
            Assert.Equal(type, plainType);
            Assert.Equal(-1, plainSize);
            Assert.Equal(HeaderReader.StandardHeaderSize, plainHeader);
            var bytes = new byte[] { (byte)(type | HeaderReader.CompressionFlag), 4, 3, 2, 1 };
            HeaderReader.ReadHeader(bytes, out var compressedType, out var size, out var header);
            Assert.Equal(type, compressedType);
            Assert.Equal(0x01020304, size);
            Assert.Equal(HeaderReader.CompressedHeaderSize, header);
        }
    }
}
