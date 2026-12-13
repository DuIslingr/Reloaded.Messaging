using System.IO.Compression;
using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Reloaded.Messaging.Benchmarks.Structures;
using Reloaded.Messaging.Extras.Runtime;

namespace Reloaded.Messaging.Benchmarks;

/// <summary>
/// Per-message cost of <see cref="BrotliCompressor"/> on a realistic payload
/// (a JSON array of mod configurations), compared with a streaming encoder/decoder
/// created per message.
/// </summary>
[MemoryDiagnoser]
public class BrotliCompressorBenchmark
{
    [Params(1, 20, 200)]
    public int NumMods { get; set; }

    private byte[] _uncompressed = null!;
    private byte[] _compressed = null!;
    private byte[] _output = null!;
    private byte[] _decompressed = null!;
    private BrotliCompressor _default;
    private BrotliCompressor _quality4;

    [GlobalSetup]
    public void Setup()
    {
        _uncompressed = JsonSerializer.SerializeToUtf8Bytes(ModConfig.Create<ModConfig>(NumMods));
        _default = new BrotliCompressor();
        _quality4 = new BrotliCompressor(4);
        _output = new byte[_default.GetMaxCompressedSize(_uncompressed.Length)];
        var length = _default.Compress(_uncompressed, _output);
        _compressed = _output.AsSpan(0, length).ToArray();
        _decompressed = new byte[_uncompressed.Length];
    }

    [Benchmark(Baseline = true)]
    public int StreamingEncoderPerMessage_Q9()
    {
        using var encoder = new BrotliEncoder(9, 22);
        encoder.Compress(_uncompressed, _output, out _, out var written, true);
        return written;
    }

    [Benchmark]
    public int Compress_Default() => _default.Compress(_uncompressed, _output);

    [Benchmark]
    public int Compress_Quality4() => _quality4.Compress(_uncompressed, _output);

    [Benchmark]
    public int StreamingDecoderPerMessage()
    {
        using var decoder = new BrotliDecoder();
        decoder.Decompress(_compressed, _decompressed, out _, out var written);
        return written;
    }

    [Benchmark]
    public int Decompress()
    {
        _default.Decompress(_compressed, _decompressed);
        return _decompressed.Length;
    }
}
