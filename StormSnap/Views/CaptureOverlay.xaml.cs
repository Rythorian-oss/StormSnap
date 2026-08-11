using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace StormSnap.Views
{
    public partial class CaptureOverlay : Window, IDisposable
    {
        private Point _startPoint;
        private bool _isSelecting;
        private bool _disposed;

        public event Action<Rect>? RegionCaptured;

        public CaptureOverlay()
        {
            InitializeComponent();
            
            // Ensure UI thread affinity
            if (Application.Current?.Dispatcher.CheckAccess() != true)
            {
                throw new InvalidOperationException("CaptureOverlay must be created on the UI thread.");
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                _startPoint = e.GetPosition(this);
                _isSelecting = true;
                
                if (SelectionRect != null)
                {
                    SelectionRect.Visibility = Visibility.Visible;
                    SelectionRect.SetValue(Canvas.LeftProperty, _startPoint.X);
                    SelectionRect.SetValue(Canvas.TopProperty, _startPoint.Y);
                    SelectionRect.Width = 0;
                    SelectionRect.Height = 0;
                }
                
                CaptureMouse();
            }
            catch (Exception ex)
            {
                HandleError("MouseLeftButtonDown", ex);
                _isSelecting = false;
            }
        }

        private void Window_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isSelecting || SelectionRect == null) return;

            try
            {
                var pos = e.GetPosition(this);
                
                // Optimize: Only update if position changed significantly
                double x = Math.Min(pos.X, _startPoint.X);
                double y = Math.Min(pos.Y, _startPoint.Y);
                double w = Math.Abs(pos.X - _startPoint.X);
                double h = Math.Abs(pos.Y - _startPoint.Y);

                // Prevent excessive updates for tiny movements
                if (Math.Abs(w - SelectionRect.Width) < 0.5 && 
                    Math.Abs(h - SelectionRect.Height) < 0.5 &&
                    Math.Abs(x - (double)SelectionRect.GetValue(Canvas.LeftProperty)) < 0.5 &&
                    Math.Abs(y - (double)SelectionRect.GetValue(Canvas.TopProperty)) < 0.5)
                {
                    return;
                }

                SelectionRect.SetValue(Canvas.LeftProperty, x);
                SelectionRect.SetValue(Canvas.TopProperty, y);
                SelectionRect.Width = w;
                SelectionRect.Height = h;
            }
            catch (Exception ex)
            {
                HandleError("MouseMove", ex);
            }
        }

        private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isSelecting) return;

            try
            {
                _isSelecting = false;
                ReleaseMouseCapture();

                if (SelectionRect == null)
                {
                    Close();
                    return;
                }

                double x = (double)SelectionRect.GetValue(Canvas.LeftProperty);
                double y = (double)SelectionRect.GetValue(Canvas.TopProperty);
                double w = SelectionRect.Width;
                double h = SelectionRect.Height;

                // Validate and invoke event on UI thread
                if (w > 1 && h > 1) // Minimum 1px selection
                {
                    var rect = new Rect(x, y, w, h);
                    InvokeRegionCaptured(rect);
                }

                Close();
            }
            catch (Exception ex)
            {
                HandleError("MouseLeftButtonUp", ex);
                Close();
            }
        }

        private void InvokeRegionCaptured(Rect rect)
        {
            try
            {
                if (RegionCaptured == null) return;

                // Ensure event is invoked on UI thread
                if (Application.Current?.Dispatcher.CheckAccess() == true)
                {
                    RegionCaptured.Invoke(rect);
                }
                else
                {
                    Application.Current?.Dispatcher.Invoke(() => RegionCaptured?.Invoke(rect));
                }
            }
            catch (Exception ex)
            {
                HandleError("RegionCaptured invocation", ex);
            }
        }

        private void HandleError(string context, Exception ex)
        {
            // Log error (implement proper logging in production)
            System.Diagnostics.Debug.WriteLine($"[CaptureOverlay Error] {context}: {ex.Message}");
            
            // Optionally show user-friendly error
            // MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        protected override void OnClosed(EventArgs e)
        {
            try
            {
                if (_isSelecting)
                {
                    _isSelecting = false;
                    ReleaseMouseCapture();
                }
                
                // Unsubscribe from events if any
                RegionCaptured = null;
            }
            finally
            {
                base.OnClosed(e);
            }
        }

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
                // Clean up managed resources
                if (_isSelecting)
                {
                    _isSelecting = false;
                    ReleaseMouseCapture();
                }
                
                RegionCaptured = null;
            }

            // Clean up unmanaged resources (if any)

            _disposed = true;
        }

        ~CaptureOverlay()
        {
            Dispose(false);
        }
    }
}   