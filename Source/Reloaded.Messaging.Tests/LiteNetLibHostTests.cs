using System;
using System.Net;
using LiteNetLib;
using System.Threading.Tasks;
using Reloaded.Messaging.Host.LiteNetLib;
using Reloaded.Messaging.Messages;
using Reloaded.Messaging.Tests.Messages;
using Reloaded.Messaging.Utilities;
using Xunit;

namespace Reloaded.Messaging.Tests;

public class TestingHosts : IDisposable
{
    private const string DefaultPassword = "SwagSwagSwag";
    public LiteNetLibHost<MessageDispatcher<LiteNetLibState>> Server;
    public LiteNetLibHost<MessageDispatcher<LiteNetLibState>> Client;

    public TestingHosts()
    {
        Server = new LiteNetLibHost<MessageDispatcher<LiteNetLibState>>(true, new MessageDispatcher<LiteNetLibState>(), DefaultPassword);
        Client = new LiteNetLibHost<MessageDispatcher<LiteNetLibState>>(true, new MessageDispatcher<LiteNetLibState>(), DefaultPassword);

        Server.Manager.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, 0);
        Client.Manager.Start(IPAddress.Loopback, IPAddress.IPv6Loopback, 0);
        Client.Manager.Connect(new IPEndPoint(IPAddress.Loopback, Server.Manager.LocalPort), DefaultPassword);

#if DEBUG
        Server.Manager.DisconnectTimeout = int.MaxValue;
        Client.Manager.DisconnectTimeout = int.MaxValue;
#endif
    }

    public void Dispose()
    {
        Server?.Dispose();
        Client?.Dispose();
    }

    [Fact(Timeout = 20000)]
    public async Task SendAndReceiveMessage()
    {
        // Arrange/Setup Host
        var messageHandler = new LiteNetLibMessageHandler();
        default(Vector3).AddToDispatcher(messageHandler, ref Server.Dispatcher);
        
        // Send sample message.
        var sample = new Vector3(0.0f, 1.0f, 2.0f);
        using var serialized = sample.Serialize(ref sample);
        await WaitForConnection();
        Client.SendFirstPeer(serialized.Span);
        
        // Wait for response.
        var (received, state) = await WithTimeout(messageHandler.Result.Task, "The owned loopback message was not received.");

        Assert.Equal(sample, received);
        Assert.NotNull(state.Peer);
        Assert.NotNull(state.Reader);
    }

    [Fact(Timeout = 20000)]
    public async Task MalformedMessageIsReportedAndLaterMessagesStillArrive()
    {
        var messageHandler = new LiteNetLibMessageHandler();
        default(Vector3).AddToDispatcher(messageHandler, ref Server.Dispatcher);
        var error = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        Server.ReceiveError += (peer, exception) => error.TrySetResult(exception);
        await WaitForConnection();

        // A compressed-message flag with no size after it: the header reader rejects it.
        Client.SendFirstPeer(new byte[] { HeaderReader.CompressionFlag });
        var sample = new Vector3(3.0f, 4.0f, 5.0f);
        using var serialized = sample.Serialize(ref sample);
        Client.SendFirstPeer(serialized.Span);

        Assert.IsType<ArgumentException>(await WithTimeout(error.Task, "The malformed message was not reported."));
        var (received, _) = await WithTimeout(messageHandler.Result.Task, "The message after the malformed one was not received.");
        Assert.Equal(sample, received);
    }

    [Fact(Timeout = 20000)]
    public async Task ThrowingReceiveErrorSubscriberDoesNotStopOtherSubscribersOrLaterMessages()
    {
        var messageHandler = new LiteNetLibMessageHandler();
        default(Vector3).AddToDispatcher(messageHandler, ref Server.Dispatcher);
        var error = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        Server.ReceiveError += (peer, exception) => throw new InvalidOperationException("Subscriber failure.");
        Server.ReceiveError += (peer, exception) => error.TrySetResult(exception);
        await WaitForConnection();

        Client.SendFirstPeer(new byte[] { HeaderReader.CompressionFlag });
        var sample = new Vector3(6.0f, 7.0f, 8.0f);
        using var serialized = sample.Serialize(ref sample);
        Client.SendFirstPeer(serialized.Span);

        Assert.IsType<ArgumentException>(await WithTimeout(error.Task, "The second subscriber did not get the error."));
        var (received, _) = await WithTimeout(messageHandler.Result.Task, "The message after the malformed one was not received.");
        Assert.Equal(sample, received);
    }

    private async Task WaitForConnection()
    {
        var connectDeadline = DateTime.UtcNow.AddSeconds(5);
        while (Client.Manager.ConnectedPeersCount == 0 || Server.Manager.ConnectedPeersCount == 0)
        {
            if (DateTime.UtcNow >= connectDeadline)
                throw new TimeoutException("The owned loopback peers did not connect.");
            await Task.Delay(10);
        }
    }

    private static async Task<T> WithTimeout<T>(Task<T> task, string message)
    {
        if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(5))) != task)
            throw new TimeoutException(message);
        return await task;
    }

    public class LiteNetLibMessageHandler : IMsgRefAction<Vector3, LiteNetLibState>
    {
        // Received value and state are published together, so a reader never sees one without the other.
        public readonly TaskCompletionSource<(Vector3 Received, LiteNetLibState State)> Result = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void OnMessageReceive(ref Vector3 received, ref LiteNetLibState data) => Result.TrySetResult((received, data));
    }
}