using System;
using System.Buffers;
using Reloaded.Messaging.Interfaces;
using Reloaded.Messaging.Interfaces.Utilities;
using Reloaded.Messaging.Messages;
using Reloaded.Messaging.Serializer.ReloadedMemory;
using Reloaded.Messaging.Tests.Messages;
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

    [Fact]
    public void FailedSerializationDoesNotLeakIntoTheNextMessage()
    {
        var failing = new ThrowingMessage();
        Assert.Throws<InvalidOperationException>(() =>
            MessageWriter<ThrowingMessage, ThrowingSerializer, NullCompressor>.Serialize(ref failing));

        var sample = new Vector3(1, 2, 3);
        using var packed = MessageWriter<Vector3, UnmanagedReloadedMemorySerializer<Vector3>, NullCompressor>.Serialize(ref sample);
        Assert.Equal(HeaderReader.StandardHeaderSize + 12, packed.Span.Length);
        Assert.Equal((byte)MessageType.Vector3, packed.Span[0]);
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

    public struct ThrowingMessage : IMessage<ThrowingMessage, ThrowingSerializer, NullCompressor>
    {
        public sbyte GetMessageType() => 101;
        public ThrowingSerializer GetSerializer() => new();
        public NullCompressor? GetCompressor() => null;
    }

    public struct ThrowingSerializer : ISerializer<ThrowingMessage>
    {
        public ThrowingMessage Deserialize(Span<byte> serialized) => default;
        public void Serialize(ref ThrowingMessage item, IBufferWriter<byte> writer)
        {
            writer.Write(new byte[] { 1, 2, 3 });
            throw new InvalidOperationException("Serializer failed part way through.");
        }
    }
}
