using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;

/// <summary>
/// A WebSocket endpoint of the web app: connects to its URI and keeps the connection (a heartbeat every HeartbeatInterval, connecting
/// again whenever it fails or drops), and carries messages both ways as JSON text: { "type": "...", "data": { ... } }.
/// Any module subscribes to a message type to receive its data (see Subscribe). The handlers run on Unity's main thread, when the
/// owner dispatches the received messages (see DispatchReceived), so they may change the scene.
/// The socket is worked on background threads only, its shutdown included: closing a socket can wait for its pending receive,
/// which must never hold up the main thread (it froze the editor leaving play mode).
/// </summary>
public class NetworkEndPoint
{
    private const int RetryIntervalMilliseconds = 500;
    private const int HeartbeatIntervalMilliseconds = 1000; // Well within the web app's first heartbeat timeout (2.5 s).
    private const int ReceiveBufferSize = 4096;

    private static readonly byte[] heartbeat = Encoding.UTF8.GetBytes("heartbeat");
    private static readonly JsonSerializerSettings sendSettings = new JsonSerializerSettings
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(), // As the web app's JSON.
    };

    // A message's envelope (the web server's OverlayMessage). The field names are the JSON's.
    private class Envelope
    {
        public string type;
        public JToken data;
    }

    // A subscriber's handler, and how to call it with a message's data.
    private struct Subscription
    {
        public Delegate Handler;
        public Action<JToken> Invoke;
    }

    public Uri Uri { get; }

    // Written by the background connection loop, read on the main thread.
    public bool IsConnected => isConnected;
    private volatile bool isConnected;

#if UNITY_EDITOR
    // Editor only: off, the endpoint acts as frozen (no heartbeat, no reconnecting), to test the web app's heartbeat timeouts.
    public bool KeepConnection
    {
        get => keepConnection;
        set => keepConnection = value;
    }
    private volatile bool keepConnection = true;
#endif

    private readonly Dictionary<string, List<Subscription>> subscriptions = new Dictionary<string, List<Subscription>>(); // Main thread only.
    private readonly ConcurrentQueue<string> receivedMessages = new ConcurrentQueue<string>(); // From the connection loop to DispatchReceived.
    private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1); // A WebSocket sends one message at a time.

    private CancellationTokenSource lifetime;
    private volatile ClientWebSocket currentSocket; // The open one, aborted on Stop.

    /// <summary>
    /// Creates the endpoint of the URI. It connects once started (see Start).
    /// </summary>
    public NetworkEndPoint(Uri uri)
    {
        Uri = uri;
    }

    /// <summary>
    /// Starts connecting on a background thread, and keeps connecting until stopped.
    /// </summary>
    public void Start()
    {
        lifetime = new CancellationTokenSource();
        var cancellation = lifetime.Token;
        Task.Run(() => KeepConnectedAsync(cancellation));

        return;
    }

    /// <summary>
    /// Stops connecting, and closes the connection: on a background thread, so the caller never waits for the socket to shut down.
    /// Aborting the socket also ends its pending receive.
    /// </summary>
    public void Stop()
    {
        var lifetimeToCancel = lifetime;
        var socketToAbort = currentSocket;
        Task.Run(() =>
        {
            lifetimeToCancel?.Cancel();
            socketToAbort?.Abort();
        });

        return;
    }

    /// <summary>
    /// Subscribes the handler to the messages of the type: each one's data, converted to T (names match ignoring case).
    /// Called on the main thread; the handler runs there (see DispatchReceived).
    /// </summary>
    public void Subscribe<T>(string type, Action<T> handler)
    {
        if (!subscriptions.TryGetValue(type, out var typeSubscriptions))
        {
            typeSubscriptions = new List<Subscription>();
            subscriptions.Add(type, typeSubscriptions);
        }

        typeSubscriptions.Add(new Subscription
        {
            Handler = handler,
            Invoke = data => handler(data.ToObject<T>()),
        });

        return;
    }

    /// <summary>
    /// Unsubscribes the handler from the messages of the type.
    /// </summary>
    public void Unsubscribe<T>(string type, Action<T> handler)
    {
        if (subscriptions.TryGetValue(type, out var typeSubscriptions))
            typeSubscriptions.RemoveAll(subscription => subscription.Handler.Equals(handler));

        return;
    }

    /// <summary>
    /// Sends a message of the type with the data (camelCase JSON, as the web app's), on a background thread.
    /// Without a connection, it is dropped and reported.
    /// </summary>
    public void Send<T>(string type, T data)
    {
        var text = JsonConvert.SerializeObject(new { type, data }, sendSettings);
        Task.Run(() => SendTextAsync(text));

        return;
    }

    /// <summary>
    /// Hands the messages received since the last call to their subscribers, on the calling thread: the main thread
    /// (NetworkManager.Update). A message of a type nobody subscribed to is reported.
    /// </summary>
    public void DispatchReceived()
    {
        while (receivedMessages.TryDequeue(out var text))
        {
            var envelope = JsonConvert.DeserializeObject<Envelope>(text);
            if ((!subscriptions.TryGetValue(envelope.type, out var typeSubscriptions)) || (typeSubscriptions.Count == 0))
            {
                Debug.LogError($"[{nameof(NetworkEndPoint)}] A '{envelope.type}' message from {Uri} has no subscriber.");
                continue;
            }

            foreach (var subscription in typeSubscriptions.ToArray()) // A handler may unsubscribe.
                subscription.Invoke(envelope.data);
        }

        return;
    }

    /// <summary>
    /// Connects, and connects again every RetryInterval whenever it fails or drops, until stopped. While the connection is not to be
    /// kept (see ShouldKeepConnection), it waits instead. Runs on background threads (started by Task.Run, no Unity context).
    /// </summary>
    private async Task KeepConnectedAsync(CancellationToken cancellation)
    {
        try
        {
            while (!cancellation.IsCancellationRequested)
            {
                if (ShouldKeepConnection())
                    await HoldConnectionAsync(cancellation);

                await Task.Delay(RetryIntervalMilliseconds, cancellation);
            }
        }
        catch (OperationCanceledException)
        {
            // Stopped.
        }

        return;
    }

    /// <summary>
    /// Connects once and holds the connection until it drops: sends a heartbeat every HeartbeatInterval, and receives the messages
    /// until the server closes it. A failed or dropped connection returns; being stopped throws OperationCanceledException.
    /// </summary>
    private async Task HoldConnectionAsync(CancellationToken cancellation)
    {
        using var socket = new ClientWebSocket();
        currentSocket = socket;
        try
        {
            await socket.ConnectAsync(Uri, cancellation);
            isConnected = true;
            Debug.Log($"[{nameof(NetworkEndPoint)}] Connected: {Uri}");

            var receiving = ReceiveMessagesAsync(socket, cancellation);
            while (!receiving.IsCompleted)
            {
                if (ShouldKeepConnection())
                    await SendAsync(socket, heartbeat, cancellation);

                await Task.WhenAny(receiving, Task.Delay(HeartbeatIntervalMilliseconds, cancellation));
            }

            await receiving;
            Debug.Log($"[{nameof(NetworkEndPoint)}] The web app closed the connection: {Uri}");
        }
        catch (Exception exception) when (!(exception is OperationCanceledException))
        {
            // Not reachable (e.g. the web app is not running yet) or dropped: connect again.
            if (isConnected)
                Debug.Log($"[{nameof(NetworkEndPoint)}] Connection lost: {Uri} ({exception.Message})");
        }
        finally
        {
            isConnected = false;
            currentSocket = null;
        }

        return;
    }

    /// <summary>
    /// Receives until the server closes the connection, queueing each text message (put together from its frames) for DispatchReceived.
    /// </summary>
    private async Task ReceiveMessagesAsync(ClientWebSocket socket, CancellationToken cancellation)
    {
        var buffer = new ArraySegment<byte>(new byte[ReceiveBufferSize]);
        using var message = new MemoryStream();

        var result = await socket.ReceiveAsync(buffer, cancellation);
        while (result.MessageType != WebSocketMessageType.Close)
        {
            message.Write(buffer.Array, 0, result.Count);
            if (result.EndOfMessage)
            {
                if (result.MessageType == WebSocketMessageType.Text)
                    receivedMessages.Enqueue(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));

                message.SetLength(0);
            }

            result = await socket.ReceiveAsync(buffer, cancellation);
        }

        return;
    }

    /// <summary>
    /// Sends a text message over the open connection, if any. Without one, it is dropped and reported.
    /// </summary>
    private async Task SendTextAsync(string text)
    {
        var socket = currentSocket;
        if ((socket == null) || (!isConnected))
        {
            Debug.LogError($"[{nameof(NetworkEndPoint)}] Not connected to {Uri}: a message was not sent.");
            return;
        }

        try
        {
            await SendAsync(socket, Encoding.UTF8.GetBytes(text), lifetime.Token);
        }
        catch (Exception exception) when (!(exception is OperationCanceledException))
        {
            Debug.LogError($"[{nameof(NetworkEndPoint)}] A message to {Uri} was not sent: {exception.Message}");
        }

        return;
    }

    /// <summary>
    /// Sends one text message, one at a time (heartbeats and messages share the socket).
    /// </summary>
    private async Task SendAsync(ClientWebSocket socket, byte[] bytes, CancellationToken cancellation)
    {
        await sendLock.WaitAsync(cancellation);
        try
        {
            await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cancellation);
        }
        finally
        {
            sendLock.Release();
        }

        return;
    }

    /// <summary>
    /// Returns whether to keep the connection: send heartbeats, and connect again when it drops. Always, except in the editor while
    /// KeepConnection is off: the endpoint then acts as frozen.
    /// </summary>
    private bool ShouldKeepConnection()
    {
#if UNITY_EDITOR
        return keepConnection;
#else
        return true;
#endif
    }
}
