using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace StormSnap.Services
{
    /// <summary>
    /// Provides thread-safe, memory-optimized image loading and saving operations.
    /// Implements best practices for WPF bitmap handling in .NET 8+.
    /// </summary>
    public sealed class ImageIOService : IImageIOService
    {
        // Maximum dimension for thumbnail/cache to prevent memory exhaustion
        private const int MaxDecodeDimension = 4096;

        /// <summary>
        /// Loads an image from file with memory optimization and proper error handling.
        /// Uses BitmapCacheOption.OnLoad to release file handle immediately.
        /// </summary>
        /// <param name="filePath">Absolute or relative path to image file</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <param name="maxDimension">Optional maximum dimension for decoding (prevents memory issues)</param>
        /// <returns>Frozen BitmapSource ready for UI binding</returns>
        /// <exception cref="FileNotFoundException">Thrown when file does not exist</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when file access is denied</exception>
        /// <exception cref="NotSupportedException">Thrown when image format is unsupported</exception>
        public async Task<BitmapSource> LoadImageAsync(
            string filePath,
            CancellationToken cancellationToken = default,
            int? maxDimension = null)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty", nameof(filePath));

            // Validate file existence before attempting load
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Image file not found.", filePath);

            int decodeSize = maxDimension ?? MaxDecodeDimension;
            if (decodeSize < 1 || decodeSize > MaxDecodeDimension)
                throw new ArgumentOutOfRangeException(nameof(maxDimension), $"Decode dimension must be between 1 and {MaxDecodeDimension}.");

            return await Task.Run(() =>
            {
                try
                {
                    var bitmap = new BitmapImage();
                    
                    bitmap.BeginInit();
                    
                    // Use absolute URI to handle both absolute and relative paths correctly
                    bitmap.UriSource = new Uri(Path.GetFullPath(filePath));
                    // Critical: Load image into memory and release file handle immediately
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    
                    // Preserve original pixel format for quality
                    bitmap.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
                    
                    // Memory optimization: limit decode size to prevent exhaustion
                    bitmap.DecodePixelWidth = decodeSize;
                    
                    bitmap.EndInit();
                    
                    // Freeze for thread safety and performance (makes immutable)
                    bitmap.Freeze();
                    
                    return bitmap;
                }
                catch (FileNotFoundException)
                {
                    throw; // Re-throw specific exception
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new UnauthorizedAccessException(
                        $"Access denied to image file: {filePath}. {ex.Message}", ex);
                }
                catch (NotSupportedException ex)
                {
                    throw new NotSupportedException(
                        $"Unsupported image format: {filePath}. {ex.Message}", ex);
                }
                catch (Exception ex)
                {
                    throw new IOException(
                        $"Failed to load image from {filePath}: {ex.Message}", ex);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Saves a BitmapSource to file with proper resource management and error handling.
        /// Automatically creates directory if it doesn't exist.
        /// </summary>
        /// <param name="image">Source image to save</param>
        /// <param name="filePath">Destination file path</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <exception cref="ArgumentNullException">Thrown when image is null</exception>
        /// <exception cref="ArgumentException">Thrown when file path is invalid</exception>
        public async Task SaveImageAsync(
            BitmapSource image,
            string filePath,
            CancellationToken cancellationToken = default)
        {
            if (image == null)
                throw new ArgumentNullException(nameof(image));
            
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty", nameof(filePath));

            await Task.Run(() =>
            {
                try
                {
                    // Ensure directory exists
                    string? directory = Path.GetDirectoryName(filePath);
                    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    // Choose encoder based on file extension
                    BitmapEncoder encoder = GetEncoderForFilePath(filePath);
                    encoder.Frames.Add(BitmapFrame.Create(image));

                    // Use FileStream with explicit disposal
                    using var stream = new FileStream(
                        filePath,
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None,
                        bufferSize: 81920, // 80KB buffer for optimal I/O
                        FileOptions.SequentialScan);

                    encoder.Save(stream);
                }
                catch (UnauthorizedAccessException ex)
                {
                    throw new UnauthorizedAccessException(
                        $"Access denied to save file: {filePath}. {ex.Message}", ex);
                }
                catch (IOException ex)
                {
                    throw new IOException(
                        $"Failed to save image to {filePath}: {ex.Message}", ex);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Selects appropriate bitmap encoder based on file extension.
        /// Defaults to PNG for unknown extensions.
        /// </summary>
        private static BitmapEncoder GetEncoderForFilePath(string filePath)
        {
            string extension = Path.GetExtension(filePath).ToLowerInvariant();
            
            return extension switch
            {
                ".png" => new PngBitmapEncoder(),
                ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
                ".bmp" => new BmpBitmapEncoder(),
                ".gif" => new GifBitmapEncoder(),
                ".tiff" or ".tif" => new TiffBitmapEncoder(),
                _ => new PngBitmapEncoder() // Default to PNG
            };
        }
    }
}   