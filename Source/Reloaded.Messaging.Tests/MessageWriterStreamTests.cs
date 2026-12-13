using System;
using System.Buffers;
using Reloaded.Messaging.Interfaces;
using Reloaded.Messaging.Interfaces.Utilities;
using Reloaded.Messaging.Messages;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class MessageWriterStreamTests
{
    [Theory]
    [InlineData(200_000)]  // Compressed payload crosses the 128 KiB pooled block boundary.
    [InlineData(1_000)]
    public void CompressedPayloadSurvivesAcrossPooledBlocks(int length)
    {
        var payload = new byte[length];
        new Random(1234).NextBytes(payload);
        var message = new BlobMessage { Data = payload };

        using var packed = MessageWriter<BlobMessage, BlobSerializer, NullCompressor>.Serialize(ref message);
        HeaderReader.ReadHeader(packed.Span, out var type, out var decompressedSize, out var headerSize);
        Assert.Equal(BlobMessage.Type, type);
        Assert.Equal(length, decompressedSize);
        Assert.Equal(headerSize + length, packed.Span.Length);

        var reader = new MessageReader<BlobMessage, BlobSerializer, NullCompressor>(message);
        var result = reader.Deserialize(packed.Span.Slice(headerSize), decompressedSize);
        Assert.Equal(payload, result.Data);
    }

    public struct BlobMessage : IMessage<BlobMessage, BlobSerializer, NullCompressor>
    {
        public const sbyte Type = 100;
        public byte[] Data;
        public sbyte GetMessageType() => Type;
        public BlobSerializer GetSerializer() => new();
        public NullCompressor? GetCompressor() => new();
    }

    public struct BlobSerializer : ISerializer<BlobMessage>
    {
        public BlobMessage Deserialize(Span<byte> serialized) => new() { Data = serialized.ToArray() };
        public void Serialize(ref BlobMessage item, IBufferWriter<byte> writer) => writer.Write(item.Data);
    }
}
