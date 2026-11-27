using System.Net.WebSockets;
using System.Threading.Channels;

namespace DoW4CastTool.WebServer;

/// <summary>
/// The overlay's link to the web app: the overlay connects to /ws/overlay and stays connected while it runs.
/// Tracks whether an overlay is connected, and streams it to the web pages (/api/overlay/status) as it changes.
/// </summary>
public sealed class OverlayLink
{
    private const int ReceiveBufferSize = 4096;

    private int connectionCount;
    private event Action<bool>? ConnectionChanged;

    public bool Connected => Volatile.Read(ref connectionCount) > 0;

    /// <summary>
    /// Holds the overlay's WebSocket until it closes, is dropped, or the app stops. The overlay counts as connected meanwhile.
    /// </summary>
    public async Task HoldAsync(WebSocket socket, CancellationToken cancellation)
    {
        Interlocked.Increment(ref connectionCount);
        ConnectionChanged?.Invoke(Connected);
        try
        {
            var buffer = new byte[ReceiveBufferSize];
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer, cancellation);
                if (result.MessageType == WebSocketMessageType.Close)
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, cancellation);
            }
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException)
        {
            // Dropped (the overlay was closed or crashed) or the app is stopping: either way, no longer connected.
        }
        finally
        {
            Interlocked.Decrement(ref connectionCount);
            ConnectionChanged?.Invoke(Connected);
        }

        return;
    }

    /// <summary>
    /// Streams the connection as server-sent events ("true" / "false"): the current one, then each change, until the page or the app closes.
    /// </summary>
    public async Task StreamStatusAsync(HttpResponse response, CancellationToken cancellation)
    {
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache";

        var changes = Channel.CreateUnbounded<bool>();
        void QueueChange(bool connected) => changes.Writer.TryWrite(connected);
        ConnectionChanged += QueueChange;
        try
        {
            await WriteStatusAsync(response, Connected, cancellation);
            await foreach (var connected in changes.Reader.ReadAllAsync(cancellation))
                await WriteStatusAsync(response, connected, cancellation);
        }
        catch (OperationCanceledException)
        {
            // The page was closed or the app is stopping.
        }
        finally
        {
            ConnectionChanged -= QueueChange;
        }

        return;
    }

    /// <summary>
    /// Writes one server-sent event of the connection, and sends it at once.
    /// </summary>
    private static async Task WriteStatusAsync(HttpResponse response, bool connected, CancellationToken cancellation)
    {
        var data = (connected)
            ? "true"
            : "false";
        await response.WriteAsync($"data: {data}\n\n", cancellation);
        await response.Body.FlushAsync(cancellation);

        return;
    }
}
