using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StormSnap.Models;
using StormSnap.Services;
using StormSnap.Views;

namespace StormSnap.ViewModels
{
    public partial class MainViewModel : ViewModelBase, IDisposable
    {
        private readonly IScreenshotService _screenshotService;
        private readonly IImageIOService _imageIOService;
        private readonly IErrorNotificationService _errorNotificationService;
        private bool _disposed;

        [ObservableProperty]
        private ImageDocument? _imageDocument;

        public CropViewModel CropViewModel { get; }

        // Source-generated commands with proper async exception handling
        [RelayCommand(CanExecute = nameof(CanSave))]
        private Task SaveAsync() => SaveInternalAsync();

        [RelayCommand(CanExecute = nameof(CanUndo))]
        private void Undo()
        {
            if (ImageDocument?.Undo() == true)
            {
                UndoCommand.NotifyCanExecuteChanged();
            }
        }

        [RelayCommand(CanExecute = nameof(CanCrop))]
        private void ActivateCrop() => CropViewModel.IsActive = true;

        [RelayCommand(FlowExceptionsToTaskScheduler = true)]
        private async Task CaptureFullScreenAsync(CancellationToken token)
        {
            try
            {
                string filePath = await _screenshotService.CapturePrimaryScreenAsync()
                    .WaitAsync(token);
                
                await LoadImageFromFileAsync(filePath, token);
            }
            catch (OperationCanceledException)
            {
                // Silently cancel
            }
            catch (Exception ex)
            {
                _errorNotificationService.Notify("Capture failed", ex.Message);
            }
        }

        [RelayCommand(FlowExceptionsToTaskScheduler = true)]
        private async Task OpenFileAsync(CancellationToken token)
        {
            try
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "PNG files (*.png)|*.png|JPEG files (*.jpg;*.jpeg)|*.jpg;*.jpeg|All files (*.*)|*.*",
                    RestoreDirectory = true,
                    Title = "Open Image File"
                };

                if (dlg.ShowDialog() == true)
                {
                    await LoadImageFromFileAsync(dlg.FileName, token);
                }
            }
            catch (OperationCanceledException)
            {
                // Silently cancel
            }
            catch (Exception ex)
            {
                _errorNotificationService.Notify("Error opening image", ex.Message);
            }
        }

        [RelayCommand]
        private void OpenRegionCapture()
        {
            try
            {
                var overlay = new CaptureOverlay();
                
                // Use weak event pattern to prevent memory leaks
                overlay.RegionCaptured += OnRegionCaptured;
                overlay.Closed += (s, e) => overlay.RegionCaptured -= OnRegionCaptured;
                
                overlay.Show();
            }
            catch (Exception ex)
            {
                _errorNotificationService.Notify("Region capture failed", ex.Message);
            }
        }

        public MainViewModel(
            IScreenshotService screenshotService,
            IImageIOService imageIOService,
            IErrorNotificationService errorNotificationService)
        {
            _screenshotService = screenshotService ?? throw new ArgumentNullException(nameof(screenshotService));
            _imageIOService = imageIOService ?? throw new ArgumentNullException(nameof(imageIOService));
            _errorNotificationService = errorNotificationService ?? throw new ArgumentNullException(nameof(errorNotificationService));

            CropViewModel = new CropViewModel();

            // Subscribe to screenshot service events. Hotkey registration is
            // deferred until the main window has a native handle.
            _screenshotService.ScreenshotCaptured += OnScreenshotCaptured;
        }

        partial void OnImageDocumentChanged(ImageDocument? oldValue, ImageDocument? newValue)
        {
            oldValue?.PropertyChanged -= OnImageDocumentPropertyChanged;
            newValue?.PropertyChanged += OnImageDocumentPropertyChanged;
            SaveCommand.NotifyCanExecuteChanged();
            UndoCommand.NotifyCanExecuteChanged();
            ActivateCropCommand.NotifyCanExecuteChanged();
        }

        private void OnImageDocumentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(ImageDocument.HasUndo) or nameof(ImageDocument.IsModified))
            {
                SaveCommand.NotifyCanExecuteChanged();
                UndoCommand.NotifyCanExecuteChanged();
            }
        }

        private async Task LoadImageFromFileAsync(string filePath, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty", nameof(filePath));

            var bitmap = await _imageIOService.LoadImageAsync(filePath)
                .WaitAsync(token);
            
            var nextDocument = new ImageDocument(bitmap, filePath);
            var previousDocument = ImageDocument;
            ImageDocument = nextDocument;
            previousDocument?.Dispose();
        }

        private void OnRegionCaptured(System.Windows.Rect rect)
        {
            _ = HandleRegionCapturedAsync(rect);
        }

        private async Task HandleRegionCapturedAsync(System.Windows.Rect rect)
        {
            try
            {
                // Convert WPF Rect to appropriate format for service
                var drawingRect = new System.Drawing.Rectangle(
                    (int)rect.X, 
                    (int)rect.Y, 
                    (int)rect.Width, 
                    (int)rect.Height);

                string filePath = await _screenshotService.CaptureRectangleAsync(drawingRect);
                await LoadImageFromFileAsync(filePath, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _errorNotificationService.Notify("Region capture failed", ex.Message);
            }
        }

        private void OnScreenshotCaptured(string filePath)
        {
            _ = Application.Current?.Dispatcher.InvokeAsync(() => HandleScreenshotCapturedAsync(filePath));
        }

        private async Task HandleScreenshotCapturedAsync(string filePath)
        {
            try
            {
                await LoadImageFromFileAsync(filePath, CancellationToken.None);
            }
            catch (Exception ex)
            {
                _errorNotificationService.Notify("Failed to load screenshot", ex.Message);
            }
        }

        private bool CanSave() => ImageDocument != null;
        private bool CanUndo() => ImageDocument?.HasUndo == true;
        private bool CanCrop() => ImageDocument != null;

        private async Task SaveInternalAsync()
        {
            if (ImageDocument?.CurrentImage == null)
            {
                _errorNotificationService.Notify("Save failed", "No image to save.");
                return;
            }

            try
            {
                string? filePath = ImageDocument.FilePath;

                if (string.IsNullOrEmpty(filePath))
                {
                    var dlg = new Microsoft.Win32.SaveFileDialog
                    {
                        Filter = "PNG Image|*.png",
                        DefaultExt = "png",
                        FileName = "StormSnap.png",
                        Title = "Save Image As"
                    };

                    if (dlg.ShowDialog() == true)
                    {
                        filePath = dlg.FileName;
                        ImageDocument.SetFilePath(filePath);
                    }
                    else
                    {
                        return; // User cancelled
                    }
                }

                if (!string.IsNullOrEmpty(filePath))
                {
                    await _imageIOService.SaveImageAsync(ImageDocument.CurrentImage, filePath);
                    ImageDocument.IsModified = false;
                    _errorNotificationService.Notify("Success", "Image saved successfully.");
                }
            }
            catch (Exception ex)
            {
                _errorNotificationService.Notify("Save failed", ex.Message);
            }
        }

        public void Shutdown()
        {
            Dispose();
        }

        #region IDisposable Implementation

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // Unsubscribe from events
                _screenshotService.ScreenshotCaptured -= OnScreenshotCaptured;
                _screenshotService.Dispose();
                
                // Dispose nested ViewModels
                CropViewModel.Dispose();
                
                // Dispose image document
                ImageDocument?.Dispose();
                ImageDocument = null;
            }

            _disposed = true;
        }

        ~MainViewModel()
        {
            Dispose(false);
        }

        #endregion
    }
}   