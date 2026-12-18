using System;
using System.Buffers;
using System.IO;
using System.IO.Compression;
using Reloaded.Messaging.Interfaces;

namespace Reloaded.Messaging.Extras.Runtime;

#if NETSTANDARD2_1_OR_GREATER || NETCOREAPP3_1_OR_GREATER
/// <summary>
/// Provides brotli compression support.
/// </summary>
public struct BrotliCompressor : ICompressor
{
    private byte _quality;
    private byte _window;

    /// <summary>
    /// Creates the default brotli compressor.
    /// </summary>
    public BrotliCompressor()
    {
        _window = 22;
        _quality = 9;
    }

    /// <summary/>
    /// <param name="quality">Quality of encoder. Between 0 and 11. Recommend 9 for size/speed ratio.</param>
    /// <param name="window">Size of window.</param>
    public BrotliCompressor(byte quality, byte window = 22)
    {
        _quality = quality;
        _window = window;
    }

    /// <inheritdoc />
    public int GetMaxCompressedSize(int inputSize) => BrotliEncoder.GetMaxCompressedLength(inputSize);

    /// <inheritdoc />
    public int Compress(Span<byte> uncompressedData, Span<byte> compressedData)
    {
        // One-shot compression either produces the complete stream or fails; a partial result
        // (destination too small) must not be reported as a successful byte count.
        if (!BrotliEncoder.TryCompress(uncompressedData, compressedData, out var bytesWritten, _quality, _window))
            throw new ArgumentException("The destination is too small to hold the compressed data.", nameof(compressedData));

        return bytesWritten;
    }

    /// <inheritdoc />
    public void Decompress(Span<byte> compressedBuf, Span<byte> uncompressedBuf)
    {
        using var decoder = new BrotliDecoder();
        var status = decoder.Decompress(compressedBuf, uncompressedBuf, out var bytesRead, out var bytesWritten);
        if (status != OperationStatus.Done || bytesRead != compressedBuf.Length || bytesWritten != uncompressedBuf.Length)
            throw new InvalidDataException("The Brotli payload does not match its declared size or is incomplete.");
    }
}
#endif