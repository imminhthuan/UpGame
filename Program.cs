using System.Net.WebSockets;
using System.Text;

var app = WebApplication.CreateBuilder(args).Build();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

// Phím trên web -> mã phím Windows. Chỉnh lại cho đúng với phím KEmulator của bạn.
var keys = new Dictionary<string, int>
{
    ["Up"] = 0x26, ["Down"] = 0x28, ["Left"] = 0x25, ["Right"] = 0x27, ["Enter"] = 0x0D,
    ["SoftL"] = 0x51, ["SoftR"] = 0x57, // Q / W (đoán, chỉnh nếu khác)
    ["Star"] = 0x6A, ["Pound"] = 0x6F,  // numpad * và /
};
for (int i = 0; i <= 9; i++) keys[i.ToString()] = 0x30 + i;

// Danh sách cửa sổ giả lập có tiêu đề bắt đầu bằng "KE"
app.MapGet("/windows", () => WinApi.ListWindows("KE"));

app.Map("/ws", async ctx =>
{
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    if (!long.TryParse(ctx.Request.Query["hwnd"], out var id)) { ctx.Response.StatusCode = 400; return; }
    var hwnd = (IntPtr)id;
    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();

    // Gửi hình ~5 khung/giây
    var sender = Task.Run(async () =>
    {
        try
        {
            while (ws.State == WebSocketState.Open)
            {
                var jpg = WinApi.Capture(hwnd);
                if (jpg != null)
                    await ws.SendAsync(jpg, WebSocketMessageType.Binary, true, ctx.RequestAborted);
                await Task.Delay(200);
            }
        }
        catch { }
    });

    // Nhận phím dạng "down:Enter" / "up:Enter"
    var buf = new byte[256];
    try
    {
        while (ws.State == WebSocketState.Open)
        {
            var r = await ws.ReceiveAsync(buf, ctx.RequestAborted);
            if (r.MessageType == WebSocketMessageType.Close) break;
            var p = Encoding.UTF8.GetString(buf, 0, r.Count).Split(':');
            if (p.Length == 2 && keys.TryGetValue(p[1], out var vk))
                WinApi.Key(hwnd, vk, p[0] == "down");
        }
    }
    catch { }
    await sender;
});

app.Run("http://0.0.0.0:5000");