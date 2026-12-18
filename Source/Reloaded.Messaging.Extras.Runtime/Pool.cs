using System;
using System.Buffers;
using System.Text.Json;

namespace Reloaded.Messaging.Extras.Runtime;

internal static class Pool
{
    [ThreadStatic]
    private static Utf8JsonWriter? _sharedWriter;

    [ThreadStatic]
    private static bool _sharedWriterInUse;

    /// <summary>
    /// Writer options matching <paramref name="options"/>.
    /// JsonSerializer takes indentation and escaping from the writer, not from the serializer options.
    /// Null options (e.g. a default-constructed serializer) mean the default writer options.
    /// </summary>
    internal static JsonWriterOptions GetWriterOptions(JsonSerializerOptions? options) => options == null ? default : new()
    {
        Encoder = options.Encoder,
        Indented = options.WriteIndented
    };

    /// <summary>
    /// Rents a writer for <paramref name="output"/> using <paramref name="writerOptions"/>.
    /// Give it back with <see cref="ReturnJsonWriter"/>.
    /// </summary>
    internal static Utf8JsonWriter RentJsonWriter(IBufferWriter<byte> output, JsonWriterOptions writerOptions)
    {
        // A nested call on this thread (e.g. from a custom converter) gets its own writer,
        // so it cannot reset the one the outer call is still writing to.
        if (_sharedWriterInUse)
            return new Utf8JsonWriter(output, writerOptions);

        var writer = _sharedWriter;
        if (writer != null && HasOptions(writer, writerOptions))
        {
            writer.Reset(output);
        }
        else
        {
            writer = new Utf8JsonWriter(output, writerOptions);
            _sharedWriter = writer;
        }

        _sharedWriterInUse = true;
        return writer;
    }

    /// <summary>
    /// Returns a writer obtained from <see cref="RentJsonWriter"/>.
    /// </summary>
    internal static void ReturnJsonWriter(Utf8JsonWriter writer)
    {
        if (ReferenceEquals(writer, _sharedWriter))
            _sharedWriterInUse = false;
        else
            writer.Dispose();
    }

    private static bool HasOptions(Utf8JsonWriter writer, JsonWriterOptions options)
    {
        var current = writer.Options;
        return current.Indented == options.Indented
               && current.SkipValidation == options.SkipValidation
               && ReferenceEquals(current.Encoder, options.Encoder);
    }
}