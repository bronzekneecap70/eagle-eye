using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace EagleEye.App.Services;

/// <summary>
/// Family rules for every window: the Windows title bar has the program's background color (light and dark),
/// and a window opens on the primary display. Dialogs open in the middle of their owner.
/// </summary>
public static class WindowLook
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private const int UseImmersiveDarkMode = 20;
    private const int UseImmersiveDarkModeOld = 19;
    private const int BorderColor = 34;
    private const int CaptionColor = 35;
    private const int TextColor = 36;

    /// <summary>Applies the title bar colors now and after every theme change, for as long as the window is open.</summary>
    public static void Attach(Window window)
    {
        void Paint() => PaintTitleBar(window);
        window.SourceInitialized += (_, _) => Paint();
        Theme.Changed += Paint;
        window.Closed += (_, _) => Theme.Changed -= Paint;
    }

    private static void PaintTitleBar(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        try
        {
            var dark = Theme.IsLight ? 0 : 1;
            if (DwmSetWindowAttribute(hwnd, UseImmersiveDarkMode, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, UseImmersiveDarkModeOld, ref dark, sizeof(int));
            var caption = ColorRef(Theme.Background);
            var text = ColorRef(Theme.Text);
            DwmSetWindowAttribute(hwnd, CaptionColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(hwnd, BorderColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(hwnd, TextColor, ref text, sizeof(int));
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Windows 10 before 2004 has no colored title bars: the default one stays.
        }
    }

    /// <summary>COLORREF is 0x00BBGGRR.</summary>
    private static int ColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    /// <summary>
    /// Places the main window in the middle of the primary display (SystemParameters.WorkArea is the primary display).
    /// On a tall (vertical) display it starts tall and uses most of the height.
    /// </summary>
    public static void CenterOnPrimary(Window window)
    {
        var area = SystemParameters.WorkArea;
        if (area.Height > area.Width)
        {
            window.Width = Math.Max(window.MinWidth, area.Width * 0.96);
            window.Height = Math.Max(window.MinHeight, area.Height * 0.9);
        }
        else
        {
            if (window.Width > area.Width) window.Width = Math.Max(window.MinWidth, area.Width * 0.96);
            if (window.Height > area.Height) window.Height = Math.Max(window.MinHeight, area.Height * 0.92);
        }
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = area.Left + Math.Max(0, (area.Width - window.Width) / 2);
        window.Top = area.Top + Math.Max(0, (area.Height - window.Height) / 2);
    }
}
