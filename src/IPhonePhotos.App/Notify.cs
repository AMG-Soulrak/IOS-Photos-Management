using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace IPhonePhotos.App;

/// <summary>
/// Aviso de Windows (globo de la bandeja del sistema) para cuando una copia termina con la ventana en segundo plano.
/// Sin dependencias: usa Shell_NotifyIcon directamente y quita el icono a los pocos segundos.
/// </summary>
public static class Notify
{
    private const uint NIM_ADD = 0, NIM_DELETE = 2, NIF_ICON = 2, NIF_TIP = 4, NIF_INFO = 0x10, NIIF_INFO = 1;
    private const int IDI_INFORMATION = 32516;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID, uFlags, uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState, dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIcon(uint message, ref NotifyIconData data);
    [DllImport("user32.dll")] private static extern IntPtr LoadIcon(IntPtr instance, IntPtr name);

    /// <summary>Muestra el globo si la ventana no está activa (si el usuario la está mirando, ya lo ve). No lanza nunca.</summary>
    public static void Show(Window owner, string title, string text)
    {
        try
        {
            if (owner.IsActive) return;
            var data = new NotifyIconData
            {
                cbSize = (uint)Marshal.SizeOf<NotifyIconData>(),
                hWnd = new WindowInteropHelper(owner).Handle,
                uID = 0x1075,
                uFlags = NIF_ICON | NIF_TIP | NIF_INFO,
                hIcon = LoadIcon(IntPtr.Zero, (IntPtr)IDI_INFORMATION),
                szTip = "IOS Photos",
                szInfoTitle = title.Length > 63 ? title[..63] : title,
                szInfo = text.Length > 255 ? text[..255] : text,
                dwInfoFlags = NIIF_INFO,
            };
            if (!Shell_NotifyIcon(NIM_ADD, ref data)) return;
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
            timer.Tick += (_, _) => { timer.Stop(); Shell_NotifyIcon(NIM_DELETE, ref data); };
            timer.Start();
        }
        catch (Exception ex) when (ex is MarshalDirectiveException or DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
        {
            // el aviso es un extra: sin él la app sigue igual
        }
    }
}
