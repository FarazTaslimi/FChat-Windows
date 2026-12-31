using System.Net.WebSockets;
using System.Text;

namespace FChat.Windows.Services;

/// <summary>Small WebSocket client. It calls the event handler when the server sends chat or story changes.</summary>
public sealed class RealtimeClient : IDisposable
{
    private readonly string _token;
    private readonly Action _onEvent;
    private CancellationTokenSource? _cts;

    public RealtimeClient(string token, Action onEvent)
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

    private async Task LoopAsync(CancellationToken ct)
    {
        var retry = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ws = new ClientWebSocket();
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
                        message.Contains("story."))
                    {
                        _onEvent();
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
    }

    public void Close()
    {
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
