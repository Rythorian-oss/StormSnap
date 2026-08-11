using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using StormSnap.ViewModels;

namespace StormSnap.Views
{
    public partial class ImageViewer : UserControl, IDisposable
    {
        private Point _lastMousePos;
        private bool _isPanning;
        private bool _isDraggingCrop;
        private Point _cropStart;
        private bool _zoomPending;
        private MouseWheelEventArgs? _pendingWheelEvent;
        private bool _disposed;
        private WeakReference<MainViewModel?>? _viewModelWeakRef;

        public MainViewModel? ViewModel
        {
            get
            {
                if (_viewModelWeakRef?.TryGetTarget(out var vm) == true)
                    return vm;
                
                var vmNew = DataContext as MainViewModel;
                _viewModelWeakRef = new WeakReference<MainViewModel?>(vmNew);
                return vmNew;
            }
        }

        private ScaleTransform? _scaleTransform;
        private TranslateTransform? _translateTransform;

        public ImageViewer()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            InitializeTransforms();
            OptimizeRendering();
        }

        private void InitializeTransforms()
        {
            if (ViewerCanvas?.RenderTransform is TransformGroup transformGroup)
            {
                _scaleTransform = transformGroup.Children[0] as ScaleTransform;
                _translateTransform = transformGroup.Children[1] as TranslateTransform;

                if (_scaleTransform == null || _translateTransform == null)
                {
                    HandleError("InitializeTransforms", new InvalidOperationException("Transforms not properly initialized."));
                }
            }
            else
            {
                HandleError("InitializeTransforms", new InvalidOperationException("TransformGroup not found."));
            }
        }

        private void OptimizeRendering()
        {
            if (ViewerCanvas == null) return;

            // Enable bitmap caching
            ViewerCanvas.CacheMode = new BitmapCache();
            
            if (PresentationSource.FromVisual(this) is HwndSource hwndSource)
            {
                hwndSource.CompositionTarget.RenderMode = RenderMode.SoftwareOnly;
            }
        }

        private void ViewerCanvas_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Image?.Source == null) return;

            // Throttle zoom to render frame
            bool wasPending = _zoomPending;
            _pendingWheelEvent = e;
            _zoomPending = true;

            if (!wasPending)
            {
                CompositionTarget.Rendering += OnZoomRendering;
            }
        }

        private void OnZoomRendering(object? sender, EventArgs e)
        {
            CompositionTarget.Rendering -= OnZoomRendering;

            if (!_zoomPending || _pendingWheelEvent == null) return;

            try
            {
                _zoomPending = false;
                var wheelEvent = _pendingWheelEvent;

                if (_scaleTransform == null || Image?.Source == null) return;

                // Validate UI thread access
                if (Application.Current?.Dispatcher.CheckAccess() != true)
                {
                    Application.Current?.Dispatcher.Invoke(() => PerformZoom(wheelEvent));
                    return;
                }

                PerformZoom(wheelEvent);
            }
            catch (Exception ex)
            {
                HandleError("OnZoomRendering", ex);
            }
        }

        private void PerformZoom(MouseWheelEventArgs e)
        {
            if (_scaleTransform == null || ViewerCanvas == null) return;

            // Multiplicative zoom (better than additive)
            double zoomFactor = e.Delta > 0 ? 1.1 : 0.9;
            double newScale = Math.Max(0.1, Math.Min(10.0, _scaleTransform.ScaleX * zoomFactor));

            // Zoom toward mouse cursor
            var mousePos = e.GetPosition(ViewerCanvas);
            
            if (_translateTransform != null)
            {
                double scaleDelta = newScale / _scaleTransform.ScaleX;
                _translateTransform.X = mousePos.X - (mousePos.X - _translateTransform.X) * scaleDelta;
                _translateTransform.Y = mousePos.Y - (mousePos.Y - _translateTransform.Y) * scaleDelta;
            }

            _scaleTransform.ScaleX = newScale;
            _scaleTransform.ScaleY = newScale;

            // Update zoom indicator
            UpdateZoomIndicator(newScale);
        }

        private void UpdateZoomIndicator(double scale)
        {
            if (ZoomIndicator != null)
            {
                ZoomIndicator.Text = $"{(scale * 100):F0}%";
                ZoomIndicator.Visibility = Visibility.Visible;
                
                // Hide after 2 seconds
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                timer.Tick += (s, e) =>
                {
                    ZoomIndicator.Visibility = Visibility.Collapsed;
                    timer.Stop();
                };
                timer.Start();
            }
        }

        private void ViewerCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (ViewModel?.CropViewModel?.IsActive == true)
                {
                    StartCrop(e);
                }
                else
                {
                    StartPanning(e);
                }
            }
            catch (Exception ex)
            {
                HandleError("MouseLeftButtonDown", ex);
                ReleaseMouseCaptureSafely();
            }
        }

        private void StartCrop(MouseButtonEventArgs e)
        {
            if (ViewerCanvas == null || CropOverlay == null) return;

            _cropStart = e.GetPosition(ViewerCanvas);
            _isDraggingCrop = true;
            
            CropOverlay.Visibility = Visibility.Visible;
            CropOverlay.SetValue(Canvas.LeftProperty, _cropStart.X);
            CropOverlay.SetValue(Canvas.TopProperty, _cropStart.Y);
            CropOverlay.Width = 0;
            CropOverlay.Height = 0;

            ViewerCanvas.CaptureMouse();
        }

        private void StartPanning(MouseButtonEventArgs e)
        {
            if (ViewerCanvas == null) return;

            _isPanning = true;
            _lastMousePos = e.GetPosition(ViewerCanvas);
            ViewerCanvas.CaptureMouse();
        }

        private void ViewerCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            try
            {
                if (_isPanning)
                {
                    PerformPanning(e);
                }
                else if (_isDraggingCrop && ViewModel?.CropViewModel?.IsActive == true)
                {
                    PerformCrop(e);
                }
            }
            catch (Exception ex)
            {
                HandleError("MouseMove", ex);
            }
        }

        private void PerformPanning(MouseEventArgs e)
        {
            if (_translateTransform == null || ViewerCanvas == null) return;

            var pos = e.GetPosition(ViewerCanvas);
            var delta = pos - _lastMousePos;

            // Skip tiny movements
            if (Math.Abs(delta.X) < 0.5 && Math.Abs(delta.Y) < 0.5) return;

            _translateTransform.X += delta.X;
            _translateTransform.Y += delta.Y;
            _lastMousePos = pos;
        }

        private void PerformCrop(MouseEventArgs e)
        {
            if (ViewerCanvas == null || CropOverlay == null || ViewModel?.CropViewModel == null) return;

            var pos = e.GetPosition(ViewerCanvas);
            double x = Math.Min(pos.X, _cropStart.X);
            double y = Math.Min(pos.Y, _cropStart.Y);
            double w = Math.Abs(pos.X - _cropStart.X);
            double h = Math.Abs(pos.Y - _cropStart.Y);

            // Skip tiny movements
            double currentX = (double)CropOverlay.GetValue(Canvas.LeftProperty);
            double currentY = (double)CropOverlay.GetValue(Canvas.TopProperty);
            
            if (Math.Abs(w - CropOverlay.Width) < 0.5 && 
                Math.Abs(h - CropOverlay.Height) < 0.5 &&
                Math.Abs(x - currentX) < 0.5 &&
                Math.Abs(y - currentY) < 0.5)
            {
                return;
            }

            CropOverlay.SetValue(Canvas.LeftProperty, x);
            CropOverlay.SetValue(Canvas.TopProperty, y);
            CropOverlay.Width = w;
            CropOverlay.Height = h;

            // Update ViewModel with validation
            ViewModel.CropViewModel.X = Math.Max(0, x);
            ViewModel.CropViewModel.Y = Math.Max(0, y);
            ViewModel.CropViewModel.Width = Math.Max(0, w);
            ViewModel.CropViewModel.Height = Math.Max(0, h);
        }

        private void ViewerCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            try
            {
                _isPanning = false;
                _isDraggingCrop = false;
            }
            catch (Exception ex)
            {
                HandleError("MouseLeftButtonUp", ex);
            }
            finally
            {
                ReleaseMouseCaptureSafely();
            }
        }

        private void ViewerCanvas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Reset zoom and pan on right-click
            try
            {
                if (_scaleTransform != null)
                {
                    _scaleTransform.ScaleX = 1.0;
                    _scaleTransform.ScaleY = 1.0;
                }
                
                if (_translateTransform != null)
                {
                    _translateTransform.X = 0;
                    _translateTransform.Y = 0;
                }

                UpdateZoomIndicator(1.0);
                e.Handled = true;
            }
            catch (Exception ex)
            {
                HandleError("PreviewMouseRightButtonDown", ex);
            }
        }

        private void ReleaseMouseCaptureSafely()
        {
            try
            {
                if (ViewerCanvas?.IsMouseCaptured == true)
                {
                    ViewerCanvas.ReleaseMouseCapture();
                }
            }
            catch (Exception ex)
            {
                HandleError("ReleaseMouseCapture", ex);
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Cleanup();
        }

        private void Cleanup()
        {
            try
            {
                // Unsubscribe from events
                CompositionTarget.Rendering -= OnZoomRendering;
                Loaded -= OnLoaded;
                Unloaded -= OnUnloaded;

                // Release mouse capture
                ReleaseMouseCaptureSafely();

                // Clear transforms
                _scaleTransform = null;
                _translateTransform = null;

                // Clear weak reference
                _viewModelWeakRef = null;

                // Reset state
                _isPanning = false;
                _isDraggingCrop = false;
                _zoomPending = false;
                _pendingWheelEvent = null;
            }
            catch (Exception ex)
            {
                HandleError("Cleanup", ex);
            }
        }

        private void HandleError(string context, Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ImageViewer Error] {context}: {ex.Message}");
            System.Diagnostics.Debug.WriteLine(ex.StackTrace);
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
                Cleanup();
            }

            _disposed = true;
        }

        ~ImageViewer()
        {
            Dispose(false);
        }

        #endregion
    }
}   