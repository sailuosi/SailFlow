using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace sailflow.scenario.wpf;

/// <summary>
/// 将系统标题栏切到深色，并尽量对齐工作台 Bg0 / Ink / Line。
/// </summary>
static class DarkTitleBar
{
    const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
    const int DwmwaUseImmersiveDarkMode = 20;
    const int DwmwaBorderColor = 34;
    const int DwmwaCaptionColor = 35;
    const int DwmwaTextColor = 36;

    // COLORREF = 0x00BBGGRR；对齐 App.xaml 的 Bg0 / Ink / Line
    const int CaptionColorBgr = 0x000F0906; // #06090F
    const int TextColorBgr = 0x00F8EEE8;    // #E8EEF8
    const int BorderColorBgr = 0x00463224;  // #243246

    [DllImport("dwmapi.dll", PreserveSig = true)]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void Apply(Window window)
    {
        void ApplyNow()
        {
            var hwnd = new WindowInteropHelper(window).EnsureHandle();
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            var dark = 1;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeBefore20H1, ref dark, sizeof(int));

            var caption = CaptionColorBgr;
            var text = TextColorBgr;
            var border = BorderColorBgr;
            _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref caption, sizeof(int));
            _ = DwmSetWindowAttribute(hwnd, DwmwaTextColor, ref text, sizeof(int));
            _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref border, sizeof(int));
        }

        if (window.IsLoaded)
        {
            ApplyNow();
            return;
        }

        window.SourceInitialized += (_, _) => ApplyNow();
    }
}
