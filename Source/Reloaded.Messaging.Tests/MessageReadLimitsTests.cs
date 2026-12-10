using System;
using System.IO;
using Reloaded.Messaging.Interfaces.Utilities;
using Reloaded.Messaging.Messages;
using Reloaded.Messaging.Serializer.ReloadedMemory;
using Reloaded.Messaging.Tests.Messages;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class MessageReadLimitsTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void NonPositiveBudgetIsRejected(int maximum)
    {
        var sample = new Vector3ReloadedMemoryDummyCompression(1, 2, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => new MessageReader<Vector3ReloadedMemoryDummyCompression,
            UnmanagedReloadedMemorySerializer<Vector3ReloadedMemoryDummyCompression>, NullCompressor>(sample, maximum));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(13)]
    public void DeclaredSizeOutsideBudgetIsRejectedBeforeDecompression(int declared)
    {
        var sample = new Vector3ReloadedMemoryDummyCompression(1, 2, 3);
        var reader = new MessageReader<Vector3ReloadedMemoryDummyCompression,
            UnmanagedReloadedMemorySerializer<Vector3ReloadedMemoryDummyCompression>, NullCompressor>(sample, 12);
        // NullCompressor would reject this payload with ArgumentException if called.
        Assert.Throws<InvalidDataException>(() => reader.Deserialize(Array.Empty<byte>(), declared));
    }

    [Fact]
    public void ExactBudgetRoundTripsAndDefaultBudgetRejectsAnExcessiveDeclaration()
    {
        var sample = new Vector3ReloadedMemoryDummyCompression(1, 2, 3);
        using var packed = MessageWriter<Vector3ReloadedMemoryDummyCompression,
            UnmanagedReloadedMemorySerializer<Vector3ReloadedMemoryDummyCompression>, NullCompressor>.Serialize(ref sample);
        var reader = new MessageReader<Vector3ReloadedMemoryDummyCompression,
            UnmanagedReloadedMemorySerializer<Vector3ReloadedMemoryDummyCompression>, NullCompressor>(sample, 12);
        Assert.Equal(sample, reader.Deserialize(packed.Span.Slice(HeaderReader.CompressedHeaderSize), 12));
        var defaults = new MessageReader<Vector3ReloadedMemoryDummyCompression,
            UnmanagedReloadedMemorySerializer<Vector3ReloadedMemoryDummyCompression>, NullCompressor>(sample);
        Assert.Throws<InvalidDataException>(() => defaults.Deserialize(Array.Empty<byte>(),
            MessageReader<Vector3ReloadedMemoryDummyCompression, UnmanagedReloadedMemorySerializer<Vector3ReloadedMemoryDummyCompression>, NullCompressor>.DefaultMaxDecompressedSize + 1));
    }

    [Fact]
    public void RawSerializerRejectsShortInputAndRetainsPrefixReads()
    {
        var serializer = new UnmanagedReloadedMemorySerializer<int>();
        Assert.Throws<ArgumentException>(() => serializer.Deserialize(new byte[sizeof(int) - 1]));
        var bytes = new byte[sizeof(int) + 1];
        BitConverter.GetBytes(42).CopyTo(bytes, 0);
        Assert.Equal(42, serializer.Deserialize(bytes));
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(4, 3)]
    public void NullCompressorRejectsInconsistentLengths(int input, int output)
    {
        Assert.Throws<ArgumentException>(() => new NullCompressor().Decompress(new byte[input], new byte[output]));
    }
}
