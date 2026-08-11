using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace StormSnap.ViewModels
{
    public class CaptureViewModel : ViewModelBase, IDisposable
    {
        // Cached PropertyChangedEventArgs to reduce allocations
        private static readonly PropertyChangedEventArgs XArgs = new(nameof(X));
        private static readonly PropertyChangedEventArgs YArgs = new(nameof(Y));
        private static readonly PropertyChangedEventArgs WidthArgs = new(nameof(Width));
        private static readonly PropertyChangedEventArgs HeightArgs = new(nameof(Height));

        private Point _topLeft;
        private Point _bottomRight;
        private bool _disposed;
        private readonly Dispatcher _dispatcher;

        // Thread-safe computed properties
        public double X
        {
            get
            {
                VerifyAccess();
                return Math.Min(_topLeft.X, _bottomRight.X);
            }
        }

        public double Y
        {
            get
            {
                VerifyAccess();
                return Math.Min(_topLeft.Y, _bottomRight.Y);
            }
        }

        public double Width
        {
            get
            {
                VerifyAccess();
                return Math.Abs(_bottomRight.X - _topLeft.X);
            }
        }

        public double Height
        {
            get
            {
                VerifyAccess();
                return Math.Abs(_bottomRight.Y - _topLeft.Y);
            }
        }

        public ICommand StartSelectionCommand { get; }
        public ICommand UpdateSelectionCommand { get; }
        public ICommand EndSelectionCommand { get; }
        public ICommand CaptureCommand { get; }
        public ICommand CancelCommand { get; }

        public event Action<Rect>? RegionCaptured;
        public event Action? Cancelled;

        public CaptureViewModel() : this(Dispatcher.CurrentDispatcher)
        {
        }

        internal CaptureViewModel(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

            StartSelectionCommand = new RelayCommand<Point>(ExecuteStartSelection);
            UpdateSelectionCommand = new RelayCommand<Point>(ExecuteUpdateSelection);
            EndSelectionCommand = new RelayCommand<Point>(ExecuteEndSelection);
            CaptureCommand = new RelayCommand(ExecuteCapture, CanExecuteCapture);
            CancelCommand = new RelayCommand(ExecuteCancel);
        }

        private void ExecuteStartSelection(Point parameter)
        {
            try
            {
                if (!ValidatePoint(parameter)) return;

                _topLeft = parameter;
                _bottomRight = parameter;
                
                NotifyPropertiesChanged();
                ((RelayCommand)CaptureCommand).NotifyCanExecuteChanged();
            }
            catch (Exception ex)
            {
                HandleError("ExecuteStartSelection", ex);
            }
        }

        private void ExecuteUpdateSelection(Point parameter)
        {
            try
            {
                if (!ValidatePoint(parameter)) return;

                _bottomRight = parameter;
                NotifyPropertiesChanged();
            }
            catch (Exception ex)
            {
                HandleError("ExecuteUpdateSelection", ex);
            }
        }

        private void ExecuteEndSelection(Point parameter)
        {
            try
            {
                if (!ValidatePoint(parameter)) return;

                _bottomRight = parameter;
                NotifyPropertiesChanged();
                ((RelayCommand)CaptureCommand).NotifyCanExecuteChanged();
            }
            catch (Exception ex)
            {
                HandleError("ExecuteEndSelection", ex);
            }
        }

        private bool CanExecuteCapture(object? parameter)
        {
            return Width > 1 && Height > 1;
        }

        private void ExecuteCapture(object? parameter)
        {
            try
            {
                if (!IsValidSelection())
                {
                    HandleError("ExecuteCapture", new InvalidOperationException("Invalid selection."));
                    return;
                }

                // Use WPF-native Rect instead of System.Drawing.Rectangle
                var rect = new Rect(X, Y, Width, Height);
                
                // Ensure event is invoked on UI thread
                if (_dispatcher.CheckAccess())
                {
                    RegionCaptured?.Invoke(rect);
                }
                else
                {
                    _dispatcher.InvokeAsync(() => RegionCaptured?.Invoke(rect));
                }
            }
            catch (Exception ex)
            {
                HandleError("ExecuteCapture", ex);
            }
        }

        private void ExecuteCancel(object? parameter)
        {
            try
            {
                // Reset selection
                _topLeft = new Point(0, 0);
                _bottomRight = new Point(0, 0);
                NotifyPropertiesChanged();
                
                // Ensure event is invoked on UI thread
                if (_dispatcher.CheckAccess())
                {
                    Cancelled?.Invoke();
                }
                else
                {
                    _dispatcher.InvokeAsync(() => Cancelled?.Invoke());
                }
            }
            catch (Exception ex)
            {
                HandleError("ExecuteCancel", ex);
            }
        }

        private bool IsValidSelection()
        {
            var width = Width;
            var height = Height;
            
            return width > 1 && height > 1 &&
                   !double.IsNaN(width) && !double.IsNaN(height) &&
                   !double.IsInfinity(width) && !double.IsInfinity(height);
        }

        private static bool ValidatePoint(Point point)
        {
            return !double.IsNaN(point.X) && !double.IsNaN(point.Y) &&
                   !double.IsInfinity(point.X) && !double.IsInfinity(point.Y);
        }

        private void NotifyPropertiesChanged()
        {
            if (_dispatcher.CheckAccess())
            {
                OnPropertyChanged(XArgs);
                OnPropertyChanged(YArgs);
                OnPropertyChanged(WidthArgs);
                OnPropertyChanged(HeightArgs);
            }
            else
            {
                _dispatcher.InvokeAsync(() =>
                {
                    OnPropertyChanged(XArgs);
                    OnPropertyChanged(YArgs);
                    OnPropertyChanged(WidthArgs);
                    OnPropertyChanged(HeightArgs);
                });
            }
        }

        private void VerifyAccess()
        {
            if (!_dispatcher.CheckAccess())
            {
                throw new InvalidOperationException("Property access must be on the UI thread.");
            }
        }

        private void HandleError(string context, Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[CaptureViewModel Error] {context}: {ex.Message}");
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
                // Clear event handlers to prevent leaks
                RegionCaptured = null;
                Cancelled = null;
                
                // Reset state
                _topLeft = new Point(0, 0);
                _bottomRight = new Point(0, 0);
            }

            _disposed = true;
        }

        ~CaptureViewModel()
        {
            Dispose(false);
        }

        #endregion
    }
}   