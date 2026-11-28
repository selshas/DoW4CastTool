using System.Net.WebSockets;
using System.Threading.Channels;

namespace DoW4CastTool.WebServer;

/// <summary>
/// The overlay's connection as the web pages see it: whether it is connected, and how many heartbeats it has missed in a row
/// (the connection is lost at OverlayLink's MaxMissedHeartbeats).
/// </summary>
public readonly record struct OverlayStatus(bool Connected, int MissedHeartbeats);

/// <summary>
/// The overlay's link to the web app: the overlay connects to /ws/overlay and stays connected while it runs, sending heartbeats
/// (any message). Tracks the overlay's status (see OverlayStatus), and streams it to the web pages (/api/overlay/status) as it changes.
/// A heartbeat is waited for HeartbeatTimeoutSeconds, then HeartbeatTimeoutIncreaseSeconds longer after each miss (2.5s, 5s, 7.5s: 15s);
/// after MaxMissedHeartbeats misses in a row the connection is lost. A heartbeat resets the count.
/// </summary>
public sealed class OverlayLink
{
    private const int ReceiveBufferSize = 4096;
    private const double HeartbeatTimeoutSeconds = 2.5;
    private const double HeartbeatTimeoutIncreaseSeconds = 2.5;
    private const int MaxMissedHeartbeats = 3;

    private int connectionCount;
    private int missedHeartbeats; // Of the overlay's connection, in a row.
    private event Action<OverlayStatus>? StatusChanged;

    public OverlayStatus Status => new OverlayStatus(Volatile.Read(ref connectionCount) > 0, Volatile.Read(ref missedHeartbeats));

    /// <summary>
    /// Holds the overlay's WebSocket until it closes, is dropped, misses its heartbeats, or the app stops.
    /// The overlay counts as connected meanwhile.
    /// </summary>
    public async Task HoldAsync(WebSocket socket, CancellationToken cancellation)
    {
        Interlocked.Increment(ref connectionCount);
        SetMissedHeartbeats(0);
        try
        {
            await ReceiveHeartbeatsAsync(socket, cancellation);
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException)
        {
            // Dropped (the overlay was closed or crashed) or the app is stopping: either way, no longer connected.
        }
        finally
        {
            Interlocked.Decrement(ref connectionCount);
            SetMissedHeartbeats(0);
        }

        return;
    }

    /// <summary>
    /// Receives the overlay's messages, each a heartbeat, until it closes the connection or misses MaxMissedHeartbeats in a row.
    /// Each miss and each heartbeat after misses is streamed. Then the connection is aborted.
    /// The pending receive is kept across timeouts: cancelling it would abort the socket.
    /// </summary>
    private async Task ReceiveHeartbeatsAsync(WebSocket socket, CancellationToken cancellation)
    {
        var buffer = new byte[ReceiveBufferSize];
        var missed = 0;
        var receiving = socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation);
        while (missed < MaxMissedHeartbeats)
        {
            var timeout = TimeSpan.FromSeconds(HeartbeatTimeoutSeconds + (HeartbeatTimeoutIncreaseSeconds * missed));
            using var timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            var finished = await Task.WhenAny(receiving, Task.Delay(timeout, timeoutCancellation.Token));
            timeoutCancellation.Cancel();
            cancellation.ThrowIfCancellationRequested();
            if (finished != receiving)
            {
                missed++;
                SetMissedHeartbeats(missed);
                continue;
            }

            var result = await receiving;
            if (result.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellation);
                return;
            }

            if (missed > 0)
            {
                missed = 0;
                SetMissedHeartbeats(0);
            }

            receiving = socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellation);
        }

        socket.Abort(); // Lost: the overlay stopped sending heartbeats.

        return;
    }

    /// <summary>
    /// Records the missed heartbeats, and streams the status to the web pages.
    /// </summary>
    private void SetMissedHeartbeats(int count)
    {
        Volatile.Write(ref missedHeartbeats, count);
        StatusChanged?.Invoke(Status);

        return;
    }

    /// <summary>
    /// Streams the status as server-sent events (see WriteStatusAsync): the current one, then each change, until the page or the app closes.
    /// </summary>
    public async Task StreamStatusAsync(HttpResponse response, CancellationToken cancellation)
    {
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache";

        var changes = Channel.CreateUnbounded<OverlayStatus>();
        void QueueChange(OverlayStatus status) => changes.Writer.TryWrite(status);
        StatusChanged += QueueChange;
        try
        {
            await WriteStatusAsync(response, Status, cancellation);
            await foreach (var status in changes.Reader.ReadAllAsync(cancellation))
                await WriteStatusAsync(response, status, cancellation);
        }
        catch (OperationCanceledException)
        {
            // The page was closed or the app is stopping.
        }
        finally
        {
            StatusChanged -= QueueChange;
        }

        return;
    }

    /// <summary>
    /// Writes one server-sent event of the status, and sends it at once. Its data is one line of JSON:
    /// { "connected": bool, "missedHeartbeats": n, "maxMissedHeartbeats": m }.
    /// </summary>
    private static async Task WriteStatusAsync(HttpResponse response, OverlayStatus status, CancellationToken cancellation)
    {
        var connected = (status.Connected)
            ? "true"
            : "false";
        var data = $"{{\"connected\":{connected},\"missedHeartbeats\":{status.MissedHeartbeats},\"maxMissedHeartbeats\":{MaxMissedHeartbeats}}}";
        await response.WriteAsync($"data: {data}\n\n", cancellation);
        await response.Body.FlushAsync(cancellation);

        return;
    }
}
