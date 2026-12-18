using System;
using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Reloaded.Messaging.Extras.Runtime;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class JsonWriterPoolTests
{
    [Fact]
    public void WriterOptionsFollowTheSerializerOptions()
    {
        var item = new Payload { Text = "<a>" };

        var indented = Serialize(new SystemTextJsonSerializer<Payload>(new JsonSerializerOptions { WriteIndented = true }), item);
        Assert.Contains("\n", indented, StringComparison.Ordinal);

        var relaxed = Serialize(new SystemTextJsonSerializer<Payload>(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), item);
        Assert.Contains("<a>", relaxed);

        // Back to defaults on the same thread: no indentation, HTML-sensitive characters escaped.
        var defaults = Serialize(new SystemTextJsonSerializer<Payload>(), item);
        Assert.DoesNotContain("\n", defaults, StringComparison.Ordinal);
        Assert.DoesNotContain("<a>", defaults);
    }

    [Fact]
    public void DefaultValuedSerializerUsesDefaultOptions()
    {
        // default(T) skips the constructor, so Options is null.
        var json = Serialize(default(SystemTextJsonSerializer<Payload>), new Payload { Text = "<a>" });

        Assert.Equal("<a>", JsonSerializer.Deserialize<Payload>(json)!.Text);
        Assert.DoesNotContain("\n", json, StringComparison.Ordinal);
        Assert.DoesNotContain("<a>", json, StringComparison.Ordinal);
    }

    [Fact]
    public void NestedSerializeOnTheSameThreadDoesNotResetTheOuterWriter()
    {
        var outer = new Outer { Before = 1, Inner = new Inner { Text = "nested" }, After = 2 };
        var json = Serialize(new SystemTextJsonSerializer<Outer>(), outer);

        var roundTrip = JsonSerializer.Deserialize<Outer>(json)!;
        Assert.Equal(1, roundTrip.Before);
        Assert.Equal(2, roundTrip.After);
        Assert.Equal("nested", roundTrip.Inner!.Text);
    }

    private static string Serialize<T>(SystemTextJsonSerializer<T> serializer, T item)
    {
        var buffer = new ArrayBufferWriter<byte>();
        serializer.Serialize(ref item, buffer);
        return Encoding.UTF8.GetString(buffer.WrittenSpan.ToArray());
    }

    public class Payload
    {
        public string? Text { get; set; }
    }

    public class Outer
    {
        public int Before { get; set; }
        public Inner? Inner { get; set; }
        public int After { get; set; }
    }

    [JsonConverter(typeof(InnerConverter))]
    public class Inner
    {
        public string? Text { get; set; }
    }

    /// <summary>
    /// Serializes the value through the library serializer again, as a nested call on the same thread.
    /// </summary>
    public class InnerConverter : JsonConverter<Inner>
    {
        public override Inner Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => new() { Text = JsonSerializer.Deserialize<Payload>(reader.GetString()!)!.Text };

        public override void Write(Utf8JsonWriter writer, Inner value, JsonSerializerOptions options)
            => writer.WriteStringValue(Serialize(new SystemTextJsonSerializer<Payload>(), new Payload { Text = value.Text }));
    }
}
