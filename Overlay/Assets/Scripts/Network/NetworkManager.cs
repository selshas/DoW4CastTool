using System;
using System.Net;
using UnityEngine;

/// <summary>
/// The overlay's network: its endpoint of the web app, ws://localhost:{port}/ws/overlay (the web server's OverlayLink), where the
/// port is `-serverPort {PORT}`, otherwise the web server's default. Modules receive the web app's messages by subscribing to
/// Overlay (e.g. MatchDataManager, "match"); the messages are handed to them on the main thread, here in Update.
/// Connects at startup (AppInitializer waits for it, and quits without it), then connects again whenever the connection drops.
/// </summary>
[DefaultExecutionOrder(-300)]
public partial class NetworkManager : GlobalSingletonBehaviour<NetworkManager>
{
    private const int DefaultServerPort = 5170; // The web server's default -port.
    private const string OverlayEndpointPath = "/ws/overlay";

    // The web app's endpoint for the overlay.
    public NetworkEndPoint Overlay { get; private set; }

    public bool IsConnected => (Overlay != null) && Overlay.IsConnected;

    /// <summary>
    /// Creates the overlay endpoint, and starts connecting to the web app.
    /// </summary>
    protected override void OnInitialize()
    {
        Overlay = new NetworkEndPoint(new Uri($"ws://localhost:{GetServerPort()}{OverlayEndpointPath}"));
        Overlay.Start();

        return;
    }

    /// <summary>
    /// Stops the endpoint: no more connecting, the connection closed (without waiting for it).
    /// </summary>
    protected override void OnDispose()
    {
        Overlay?.Stop();

        return;
    }

    /// <summary>
    /// Hands the messages received since the last frame to their subscribers, on the main thread.
    /// </summary>
    private void Update()
    {
        Overlay?.DispatchReceived();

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

} // end of class
