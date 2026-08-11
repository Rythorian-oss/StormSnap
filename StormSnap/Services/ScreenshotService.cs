using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace StormSnap.Services
{
    public sealed class ScreenshotService : IScreenshotService
    {
        // Win32 hotkey constants
        private const int WM_HOTKEY = 0x0312;
        private const int MOD_SHIFT = 0x0004;
        private const int VK_Z = 0x5A;
        // Use a more unique ID or generate one dynamically to avoid collisions
        private const int HotkeyId = 1;

        private HwndSource? _hwndSource;
        private readonly string _saveFolder;
        private IntPtr _hwnd;
        private bool _disposed;

        public event Action<string>? ScreenshotCaptured;

        public ScreenshotService()
        {
            // Generate a semi-unique ID based on process ID to reduce collision risk
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            _saveFolder = Path.Combine(desktop, "StormSnap");
            Directory.CreateDirectory(_saveFolder);
        }

        public void RegisterHotkey()
        {
            if (_disposed || _hwndSource != null) return;

            var window = Application.Current?.MainWindow;
            if (window == null) return;

            var helper = new WindowInteropHelper(window);
            _hwnd = helper.Handle;
            if (_hwnd == IntPtr.Zero) return;

            _hwndSource = HwndSource.FromHwnd(_hwnd);
            if (_hwndSource == null) return;
            
            _hwndSource.AddHook(WndProc);
            bool ok = NativeMethods.RegisterHotKey(_hwnd, HotkeyId, MOD_SHIFT, VK_Z);
            if (!ok)
            {
                _hwndSource.RemoveHook(WndProc);
                _hwndSource = null;
                throw new InvalidOperationException("The Shift+Z global hotkey is already in use.");
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt64() == HotkeyId)
            {
                _ = CaptureAndSaveAsync();
                handled = true;
            }
            return IntPtr.Zero;
        }

        public Task<string> CapturePrimaryScreenAsync()
        {
            var screen = System.Windows.Forms.Screen.PrimaryScreen
                ?? throw new InvalidOperationException("No primary screen is available.");
            return CaptureScreenAsync(screen.Bounds);
        }

        public Task<string> CaptureRectangleAsync(Rectangle region)
        {
            if (region.Width <= 0 || region.Height <= 0)
                throw new ArgumentOutOfRangeException(nameof(region), "Capture region must have positive dimensions.");

            return CaptureScreenAsync(region);
        }

        private Task<string> CaptureScreenAsync(Rectangle region)
        {
            return Task.Run(() =>
            {
                using var bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
                using var graphics = Graphics.FromImage(bitmap);
                graphics.CopyFromScreen(region.X, region.Y, 0, 0, region.Size);

                string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff");
                string filePath = Path.Combine(_saveFolder, $"Screenshot_{timestamp}.png");
                bitmap.Save(filePath, ImageFormat.Png);
                return filePath;
            });
        }

        private async Task CaptureAndSaveAsync()
        {
            try
            {
                string filePath = await CapturePrimaryScreenAsync().ConfigureAwait(false);
                
                ScreenshotCaptured?.Invoke(filePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Screenshot error: {ex}");
            }
        }

        public void UnregisterHotkey()
        {
            if (_hwndSource != null && _hwnd != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(_hwnd, HotkeyId);
                _hwndSource.RemoveHook(WndProc);
                _hwndSource = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            UnregisterHotkey();
            ScreenshotCaptured = null;
            _disposed = true;
        }

        // Best Practice: Organize P/Invoke in a dedicated static class
        private static class NativeMethods
        {
            [DllImport("user32.dll", SetLastError = true)]
            internal static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

            [DllImport("user32.dll", SetLastError = true)]
            internal static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        }
    }
}   