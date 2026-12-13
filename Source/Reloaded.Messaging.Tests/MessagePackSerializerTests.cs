using MessagePack.Resolvers;
using Reloaded.Messaging.Serializer.MessagePack;
using Reloaded.Messaging.Tests.Messages;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class MessagePackSerializerTests
{
    [Fact]
    public void DefaultOptionsAreSharedAndContractless()
    {
        var first = new MessagePackSerializer<Vector3MessagePackNoCompression>();
        var second = new MessagePackSerializer<Vector3MessagePackNoCompression>(null);
        Assert.Same(ContractlessStandardResolver.Options, first.SerializerOptions);
        Assert.Same(ContractlessStandardResolver.Options, second.SerializerOptions);
    }

    [Fact]
    public void CustomResolverIsUsed()
    {
        var serializer = new MessagePackSerializer<Vector3MessagePackNoCompression>(StandardResolver.Instance);
        Assert.Same(StandardResolver.Instance, serializer.SerializerOptions.Resolver);
    }

    [Fact]
    public void WarmUpBuildsTheFormatter()
    {
        var serializer = new MessagePackSerializer<Vector3MessagePackNoCompression>();
        serializer.WarmUp();
        Assert.NotNull(serializer.SerializerOptions.Resolver.GetFormatter<Vector3MessagePackNoCompression>());
    }
}
