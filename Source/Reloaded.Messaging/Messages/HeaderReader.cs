using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace Reloaded.Messaging.Messages;

/// <summary>
/// Reads the header of a packed message.
/// </summary>
public struct HeaderReader
{
    /// <summary>
    /// Size of standard header, without compression.
    /// </summary>
    public const int StandardHeaderSize = 1;

    /// <summary>
    /// Size of standard header, with compression.
    /// </summary>
    public const int CompressedHeaderSize = 5;

    /// <summary/>
    public const byte CompressionFlag = 0b10000000;


    /// <summary/>
    public const int HeaderDecompressedDataSize = sizeof(uint);

    /// <summary>
    /// Reads the message header of a packaged message.
    /// </summary>
    /// <param name="data">Span containing the header at the start.</param>
    /// <param name="messageType">The type of message in this header.</param>
    /// <param name="sizeAfterDecompression">The size of the compressed payload. This is -1 if there is no compression.</param>
    /// <param name="headerSize">Size of the header at the start of the span.</param>
#if NET5_0_OR_GREATER
    [SkipLocalsInit]
#endif
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void ReadHeader(Span<byte> data, out sbyte messageType, out int sizeAfterDecompression, out int headerSize)
    {
        if (data.Length < StandardHeaderSize)
            throw new ArgumentException("The message header is incomplete.", nameof(data));

        messageType = (sbyte)data[0];

        if ((messageType & CompressionFlag) == CompressionFlag)
        {
            if (data.Length < CompressedHeaderSize)
                throw new ArgumentException("The compressed message header is incomplete.", nameof(data));

            sizeAfterDecompression = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(1, HeaderDecompressedDataSize));
            if (sizeAfterDecompression < 0)
                throw new ArgumentException("The decompressed message size cannot be negative.", nameof(data));
            messageType = (sbyte)(messageType ^ CompressionFlag);

            headerSize = CompressedHeaderSize;
            return;
        }

        headerSize = StandardHeaderSize;
        sizeAfterDecompression = -1;
    }
}