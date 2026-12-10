using Reloaded.Messaging.Interfaces;
using System;
using System.IO;
using Reloaded.Messaging.Utilities;

namespace Reloaded.Messaging.Messages;

/// <summary>
/// Struct used for deserializing of messages.
/// </summary>
/// <typeparam name="TStruct">The structure represented by the message.</typeparam>
/// <typeparam name="TSerializer">Type of serializer used.</typeparam>
/// <typeparam name="TCompressor">Type of compressor used.</typeparam>
public unsafe struct MessageReader<TStruct, TSerializer, TCompressor> where TStruct : IMessage<TStruct, TSerializer, TCompressor> 
    where TSerializer : ISerializer<TStruct> 
    where TCompressor : ICompressor
{
    /// <summary>Default per-message decompression limit: 64 MiB.</summary>
    public const int DefaultMaxDecompressedSize = 64 * 1024 * 1024;

    private readonly int _maxDecompressedSize;
    private TCompressor? _compressor;
    private TSerializer _serializer;

    /// <summary>
    /// Deserializes messages with specified type.
    /// </summary>
    /// <param name="sample">A sample structure to extract compressor and serializer from.</param>
    public MessageReader(in TStruct sample) : this(in sample, DefaultMaxDecompressedSize) { }

    /// <summary>Creates a reader with an explicit per-message decompression budget.</summary>
    /// <param name="sample">Sample providing the serializer and compressor.</param>
    /// <param name="maxDecompressedSize">Positive maximum output size in bytes.</param>
    public MessageReader(in TStruct sample, int maxDecompressedSize)
    {
        if (maxDecompressedSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxDecompressedSize));
        _maxDecompressedSize = maxDecompressedSize;
        _compressor = sample.GetCompressor();
        _serializer = sample.GetSerializer();
    }

    /// <summary>
    /// Deserializes a given set of bytes into a usable struct.
    /// </summary>
    /// <param name="serializedBytes">The raw bytes containing the message, without message header.</param>
    /// <param name="decompressedSize">Expected size after decompression, ignored if no compression will be used.</param>
    public TStruct Deserialize(Span<byte> serializedBytes, int decompressedSize)
    {
        // Get decompressor.
        if (_compressor != null)
        {
            // Validate the declared size before asking the pool for memory.
            if (decompressedSize < 0 || decompressedSize > _maxDecompressedSize)
                throw new InvalidDataException("The decompressed message exceeds the configured size budget.");

            // Decompress
            using var decompressedRental = new ArrayRental<byte>(decompressedSize);
            var decompressedSpan = decompressedRental.Span;
            _compressor.Decompress(serializedBytes, decompressedSpan);

            // Deserialize.
            return _serializer.Deserialize(decompressedSpan);
        }

        return _serializer.Deserialize(serializedBytes);
    }
}