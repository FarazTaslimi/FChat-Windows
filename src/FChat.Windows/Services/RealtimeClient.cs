using System.Net.WebSockets;
using System.Text;

namespace FChat.Windows.Services;

/// <summary>Small WebSocket client. It calls the event handler with each server event as JSON text.</summary>
public sealed class RealtimeClient : IDisposable
{
    private readonly string _token;
    private readonly Action<string> _onEvent;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private CancellationTokenSource? _cts;
    private ClientWebSocket? _socket;

    public RealtimeClient(string token, Action<string> onEvent)
    {
        _token = token;
        _onEvent = onEvent;
    }

    private static string WsBase
    {
        get
        {
            var http = Api.BaseUrl;
            if (http.StartsWith("https://", StringComparison.Ordinal))
                return "wss://" + http[8..];
            if (http.StartsWith("http://", StringComparison.Ordinal))
                return "ws://" + http[7..];
            return http;
        }
    }

    public void Connect()
    {
        if (_cts != null) return;
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _ = Task.Run(() => LoopAsync(ct));
    }

    /// <summary>Tells the server that the signed-in user is typing in a chat.</summary>
    public async Task SendTypingAsync(string chatId)
    {
        var ws = _socket;
        if (ws == null || ws.State != WebSocketState.Open) return;
        var payload = "{\"type\":\"typing\",\"chatId\":\"" + chatId.Replace("\"", "") + "\"}";
        var bytes = Encoding.UTF8.GetBytes(payload);
        await _sendLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (ws.State == WebSocketState.Open)
                await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None)
                    .ConfigureAwait(false);
        }
        catch
        {
            // A send failure is handled by the receive loop reconnect.
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        var retry = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ws = new ClientWebSocket();
                _socket = ws;
                ws.Options.SetRequestHeader("X-API-Key", Api.ApiKey);
                ws.Options.SetRequestHeader("X-Client-Source", Api.Source);
                var uri = new Uri(WsBase + "/api/ws?token=" + Uri.EscapeDataString(_token));
                await ws.ConnectAsync(uri, ct).ConfigureAwait(false);
                retry = 0;
                var buffer = new byte[4096];
                while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var text = new StringBuilder();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct).ConfigureAwait(false);
                        if (result.MessageType == WebSocketMessageType.Close) break;
                        text.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    }
                    while (!result.EndOfMessage);
                    if (result.MessageType == WebSocketMessageType.Close) break;
                    var message = text.ToString();
                    if (message.Contains("chat.refresh") ||
                        message.Contains("message.new") ||
                        message.Contains("message.updated") ||
                        message.Contains("message.deleted") ||
                        message.Contains("chat.read") ||
                        message.Contains("typing") ||
                        message.Contains("story."))
                    {
                        _onEvent(message);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Reconnect below.
            }
            _socket = null;

            if (ct.IsCancellationRequested) break;
            retry = Math.Min(retry + 1, 6);
            try
            {
                await Task.Delay(retry * 2000, ct).ConfigureAwait(false);
            }
            catch
            {
                break;
            }
        }
        _socket = null;
    }

    public void Close()
    {
        try
        {
            _socket?.Abort();
        }
        catch
        {
            // Ignore close errors.
        }
        try
        {
            _cts?.Cancel();
        }
        catch
        {
            // Ignore close errors.
        }
        _cts = null;
    }

    public void Dispose() => Close();
}
