using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

// Bản thử trên Windows: chụp cửa sổ KEmulator và gửi phím vào đó.
// Khi lên server Linux sẽ thay file này bằng bản Xvfb + xdotool.
public static class WinApi
{
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    public static List<object> ListWindows(string prefix = "KE")
    {
        var list = new List<object>();
        EnumWindows((h, _) =>
        {
            if (!IsWindowVisible(h)) return true;
            var sb = new StringBuilder(256);
            GetWindowText(h, sb, 256);
            var t = sb.ToString();
            if (t.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                list.Add(new { hwnd = h.ToInt64(), title = t });
            return true;
        }, IntPtr.Zero);
        return list;
    }

    public static byte[]? Capture(IntPtr h)
    {
        if (IsIconic(h) || !GetWindowRect(h, out var r)) return null; // cửa sổ thu nhỏ thì không chụp được
        int w = r.Right - r.Left, ht = r.Bottom - r.Top;
        if (w <= 0 || ht <= 0) return null;
        using var bmp = new Bitmap(w, ht);
        using (var g = Graphics.FromImage(bmp))
        {
            var dc = g.GetHdc();
            try { PrintWindow(h, dc, 2); } finally { g.ReleaseHdc(dc); }
        }
        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Jpeg);
        return ms.ToArray();
    }

    public static void Key(IntPtr h, int vk, bool down)
    {
        uint scan = MapVirtualKey((uint)vk, 0);
        long l = 1 | (scan << 16);
        if (!down) l |= (1L << 30) | (1L << 31);
        PostMessage(h, down ? 0x0100u : 0x0101u, (IntPtr)vk, (IntPtr)l);
    }
}