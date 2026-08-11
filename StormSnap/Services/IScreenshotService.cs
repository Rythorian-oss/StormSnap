using System;
using System.Drawing;
using System.Threading.Tasks;

namespace StormSnap.Services
{
    /// <summary>
    /// Interface for screenshot capture operations.
    /// Enables dependency injection and unit testing via mocking.
    /// </summary>
    public interface IScreenshotService : IDisposable
    {
        /// <summary>
        /// Event raised when a screenshot is captured successfully.
        /// </summary>
        event Action<string>? ScreenshotCaptured;

        /// <summary>
        /// Registers global hotkeys for screenshot capture.
        /// </summary>
        void RegisterHotkey();

        /// <summary>
        /// Unregisters global hotkeys.
        /// </summary>
        void UnregisterHotkey();

        /// <summary>
        /// Captures the entire primary screen asynchronously.
        /// </summary>
        /// <returns>File path of the saved screenshot.</returns>
        Task<string> CapturePrimaryScreenAsync();

        /// <summary>
        /// Captures a specific rectangle region asynchronously.
        /// </summary>
        /// <param name="region">The region to capture in screen coordinates.</param>
        /// <returns>File path of the saved screenshot.</returns>
        Task<string> CaptureRectangleAsync(Rectangle region);
    }
}   