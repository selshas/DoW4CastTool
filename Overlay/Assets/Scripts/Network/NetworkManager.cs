using System;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// The overlay's link to the web app: connects to ws://localhost:{port}/ws/overlay (the web server's OverlayLink), and keeps the
/// connection with heartbeats. The port is `-serverPort {PORT}`, otherwise the web server's default.
/// Connects at startup (AppInitializer waits for it, and quits without it), then connects again whenever the connection drops.
/// The socket is worked on background threads only, its shutdown included: closing a socket can wait for its pending receive,
/// which must never hold up Unity's main thread (it froze the editor leaving play mode).
/// </summary>
[DefaultExecutionOrder(-300)]
public partial class NetworkManager : GlobalSingletonBehaviour<NetworkManager>
{
    private const int DefaultServerPort = 5170; // The web server's default -port.
    private const string OverlayEndpoint = "/ws/overlay";
    private const int RetryIntervalMilliseconds = 500;
    private const int HeartbeatIntervalMilliseconds = 1000; // Well within the web app's first heartbeat timeout (2.5 s).
    private const int ReceiveBufferSize = 4096;

    private static readonly ArraySegment<byte> heartbeat = new ArraySegment<byte>(Encoding.UTF8.GetBytes("heartbeat"));

    // Written by the background connection loop, read on the main thread (e.g. AppInitializer).
    public bool IsConnected => isConnected;
    private volatile bool isConnected;

    private Uri serverUri;
    private CancellationTokenSource lifetime;
    private volatile ClientWebSocket currentSocket; // The open one, aborted on dispose.

    /// <summary>
    /// Starts connecting to the web app on a background thread, and keeps connecting until the app stops.
    /// </summary>
    protected override void OnInitialize()
    {
        serverUri = new Uri($"ws://localhost:{GetServerPort()}{OverlayEndpoint}");
        lifetime = new CancellationTokenSource();
        var cancellation = lifetime.Token;
        Task.Run(() => KeepConnectedAsync(cancellation));

        return;
    }

    /// <summary>
    /// Stops connecting, and closes the connection: on a background thread, so the main thread never waits for the socket to shut down.
    /// Aborting the socket also ends its pending receive.
    /// </summary>
    protected override void OnDispose()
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
    /// Returns the web server's port: `-serverPort`, otherwise the default. An invalid port throws: the command line is wrong.
    /// </summary>
    private static int GetServerPort()
    {
        if (!CommandLine.TryGetArg("-serverPort", out var portValue))
            return DefaultServerPort;

        if ((!int.TryParse(portValue, out var port)) || ((port < IPEndPoint.MinPort) || (port > IPEndPoint.MaxPort)))
            throw new ArgumentException($"[{nameof(NetworkManager)}] Invalid -serverPort '{portValue}': a port is {IPEndPoint.MinPort} ~ {IPEndPoint.MaxPort}.");

        return port;
    }

    /// <summary>
    /// Connects, and connects again every RetryInterval whenever it fails or drops, until the app stops. While the connection is not
    /// to be kept (see ShouldKeepConnection), it waits instead. Runs on background threads (started by Task.Run, no Unity context).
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
            // The app is stopping.
        }

        return;
    }

    /// <summary>
    /// Connects once and holds the connection until it drops: sends a heartbeat every HeartbeatInterval, and listens for the server
    /// closing it. A failed or dropped connection returns; the app stopping throws OperationCanceledException.
    /// </summary>
    private async Task HoldConnectionAsync(CancellationToken cancellation)
    {
        using var socket = new ClientWebSocket();
        currentSocket = socket;
        try
        {
            await socket.ConnectAsync(serverUri, cancellation);
            isConnected = true;
            Debug.Log($"[{nameof(NetworkManager)}] Connected to the web app: {serverUri}");

            var receiving = ReceiveUntilClosedAsync(socket, cancellation);
            while (!receiving.IsCompleted)
            {
                if (ShouldKeepConnection())
                    await socket.SendAsync(heartbeat, WebSocketMessageType.Text, true, cancellation);

                await Task.WhenAny(receiving, Task.Delay(HeartbeatIntervalMilliseconds, cancellation));
            }

            await receiving;
            Debug.Log($"[{nameof(NetworkManager)}] The web app closed the connection.");
        }
        catch (Exception exception) when (!(exception is OperationCanceledException))
        {
            // Not reachable (e.g. the web app is not running yet) or dropped: connect again.
            if (isConnected)
                Debug.Log($"[{nameof(NetworkManager)}] Connection to the web app lost: {exception.Message}");
        }
        finally
        {
            isConnected = false;
            currentSocket = null;
        }

        return;
    }

    /// <summary>
    /// Returns whether to keep the connection: send heartbeats, and connect again when it drops. Always, except in the editor while
    /// Keep Connection is off in the inspector (see NetworkManager.Inspector): the overlay then acts as frozen, to test the web app's
    /// heartbeat timeouts.
    /// </summary>
    private bool ShouldKeepConnection()
    {
#if UNITY_EDITOR
        return keepConnection;
#else
        return true;
#endif
    }

    /// <summary>
    /// Receives until the server closes the connection. (The web app sends nothing else yet.)
    /// </summary>
    private static async Task ReceiveUntilClosedAsync(ClientWebSocket socket, CancellationToken cancellation)
    {
        var buffer = new ArraySegment<byte>(new byte[ReceiveBufferSize]);
        var messageType = WebSocketMessageType.Text;
        while (messageType != WebSocketMessageType.Close)
            messageType = (await socket.ReceiveAsync(buffer, cancellation)).MessageType;

        return;
    }

} // end of class