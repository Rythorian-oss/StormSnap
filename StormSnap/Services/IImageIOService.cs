using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace StormSnap.Services
{
    /// <summary>
    /// Interface for image loading and saving operations.
    /// Enables dependency injection and unit testing via mocking.
    /// </summary>
    public interface IImageIOService
    {
        /// <summary>
        /// Loads an image from file asynchronously with memory optimization.
        /// </summary>
        /// <param name="filePath">Path to the image file.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <param name="maxDimension">Optional maximum dimension for decoding.</param>
        /// <returns>Frozen BitmapSource ready for UI binding.</returns>
        Task<BitmapSource> LoadImageAsync(
            string filePath,
            CancellationToken cancellationToken = default,
            int? maxDimension = null);

        /// <summary>
        /// Saves a BitmapSource to file asynchronously.
        /// </summary>
        /// <param name="image">Source image to save.</param>
        /// <param name="filePath">Destination file path.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        Task SaveImageAsync(
            BitmapSource image,
            string filePath,
            CancellationToken cancellationToken = default);
    }
}   