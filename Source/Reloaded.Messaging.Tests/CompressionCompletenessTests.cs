using System;
using System.IO;
using Reloaded.Messaging.Compressor.ZStandard;
using Reloaded.Messaging.Extras.Runtime;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class CompressionCompletenessTests
{
    [Fact]
    public void BrotliRejectsIncompleteInputAndAnOverstatedOutputSize()
    {
        var compressor = new BrotliCompressor();
        var input = new byte[] { 1, 2, 3, 4 };
        var buffer = new byte[compressor.GetMaxCompressedSize(input.Length)];
        var length = compressor.Compress(input, buffer);
        var packed = buffer.AsSpan(0, length).ToArray();
        Assert.Throws<InvalidDataException>(() => compressor.Decompress(packed, new byte[input.Length + 1]));
        Assert.Throws<InvalidDataException>(() => compressor.Decompress(packed.AsSpan(0, packed.Length - 1), new byte[input.Length]));
        var result = new byte[input.Length];
        compressor.Decompress(packed, result);
        Assert.Equal(input, result);
    }

    [Fact]
    public void BrotliRejectsADestinationTooSmallForTheCompressedData()
    {
        var compressor = new BrotliCompressor();
        var input = new byte[4096];
        new Random(1234).NextBytes(input);
        Assert.Throws<ArgumentException>(() => compressor.Compress(input, new byte[16]));
    }

    [Fact]
    public void ZstandardRejectsAnOverstatedOutputSize()
    {
        using var compressor = new ZStandardCompressor();
        var input = new byte[] { 1, 2, 3, 4 };
        var buffer = new byte[compressor.GetMaxCompressedSize(input.Length)];
        var length = compressor.Compress(input, buffer);
        var packed = buffer.AsSpan(0, length).ToArray();
        Assert.Throws<InvalidDataException>(() => compressor.Decompress(packed, new byte[input.Length + 1]));
        var result = new byte[input.Length];
        compressor.Decompress(packed, result);
        Assert.Equal(input, result);
    }
}
