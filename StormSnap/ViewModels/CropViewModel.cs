using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace StormSnap.ViewModels
{
    public class CropViewModel : ViewModelBase, IDisposable
    {
        // Cached PropertyChangedEventArgs to reduce allocations
        private static readonly PropertyChangedEventArgs XArgs = new(nameof(X));
        private static readonly PropertyChangedEventArgs YArgs = new(nameof(Y));
        private static readonly PropertyChangedEventArgs WidthArgs = new(nameof(Width));
        private static readonly PropertyChangedEventArgs HeightArgs = new(nameof(Height));
        private static readonly PropertyChangedEventArgs IsActiveArgs = new(nameof(IsActive));

        private double _x, _y, _width, _height;
        private bool _isActive;
        private bool _disposed;
        private readonly Dispatcher _dispatcher;

        // Thread-safe property accessors with validation
        public double X
        {
            get => _x;
            set
            {
                if (!ValidateCoordinate(value)) return;
                if (SetProperty(ref _x, value, XArgs))
                {
                    ValidateCropRectangle();
                }
            }
        }

        public double Y
        {
            get => _y;
            set
            {
                if (!ValidateCoordinate(value)) return;
                if (SetProperty(ref _y, value, YArgs))
                {
                    ValidateCropRectangle();
                }
            }
        }

        public double Width
        {
            get => _width;
            set
            {
                if (!ValidateDimension(value)) return;
                if (SetProperty(ref _width, value, WidthArgs))
                {
                    ValidateCropRectangle();
                }
            }
        }

        public double Height
        {
            get => _height;
            set
            {
                if (!ValidateDimension(value)) return;
                if (SetProperty(ref _height, value, HeightArgs))
                {
                    ValidateCropRectangle();
                }
            }
        }

        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (SetProperty(ref _isActive, value, IsActiveArgs))
                {
                    // Reset crop rectangle when deactivated
                    if (!value)
                    {
                        ResetCropRectangle();
                    }
                }
            }
        }

        public ICommand ApplyCropCommand { get; }
        public ICommand CancelCropCommand { get; }

        public event Action<Rect>? CropApplied;
        public event Action? CropCancelled;

        public CropViewModel() : this(Dispatcher.CurrentDispatcher)
        {
        }

        internal CropViewModel(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));

            ApplyCropCommand = new RelayCommand(ExecuteApplyCrop, CanExecuteApplyCrop);
            CancelCropCommand = new RelayCommand(ExecuteCancelCrop);
        }

        private bool CanExecuteApplyCrop(object? parameter)
        {
            return IsValidCropRectangle() && _isActive;
        }

        private void ExecuteApplyCrop(object? parameter)
        {
            try
            {
                if (!IsValidCropRectangle())
                {
                    HandleError("ApplyCrop", new InvalidOperationException("Invalid crop rectangle."));
                    return;
                }

                var rect = new Rect(_x, _y, _width, _height);
                
                // Ensure event is invoked on UI thread
                if (_dispatcher.CheckAccess())
                {
                    CropApplied?.Invoke(rect);
                }
                else
                {
                    _dispatcher.InvokeAsync(() => CropApplied?.Invoke(rect));
                }

                IsActive = false;
            }
            catch (Exception ex)
            {
                HandleError("ExecuteApplyCrop", ex);
            }
        }

        private void ExecuteCancelCrop(object? parameter)
        {
            try
            {
                IsActive = false;
                
                // Ensure event is invoked on UI thread
                if (_dispatcher.CheckAccess())
                {
                    CropCancelled?.Invoke();
                }
                else
                {
                    _dispatcher.InvokeAsync(() => CropCancelled?.Invoke());
                }
            }
            catch (Exception ex)
            {
                HandleError("ExecuteCancelCrop", ex);
            }
        }

        private bool IsValidCropRectangle()
        {
            return _width > 1 && _height > 1 && 
                   !double.IsNaN(_x) && !double.IsNaN(_y) &&
                   !double.IsNaN(_width) && !double.IsNaN(_height) &&
                   !double.IsInfinity(_x) && !double.IsInfinity(_y) &&
                   !double.IsInfinity(_width) && !double.IsInfinity(_height);
        }

        private void ValidateCropRectangle()
        {
            // Ensure crop rectangle stays within reasonable bounds
            if (_width < 0) _width = 0;
            if (_height < 0) _height = 0;
            
            // Notify command state change
            ((RelayCommand)ApplyCropCommand).NotifyCanExecuteChanged();
        }

        private void ResetCropRectangle()
        {
            _x = 0;
            _y = 0;
            _width = 0;
            _height = 0;
            
            // Raise all property changes
            OnPropertyChanged(XArgs);
            OnPropertyChanged(YArgs);
            OnPropertyChanged(WidthArgs);
            OnPropertyChanged(HeightArgs);
        }

        private static bool ValidateCoordinate(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool ValidateDimension(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= 0;
        }

        private new bool SetProperty<T>(ref T field, T value, PropertyChangedEventArgs args)
        {
            if (Equals(field, value)) return false;
            
            field = value;
            
            // Ensure notification on UI thread
            if (_dispatcher.CheckAccess())
            {
                OnPropertyChanged(args);
            }
            else
            {
                _dispatcher.InvokeAsync(() => OnPropertyChanged(args));
            }
            
            return true;
        }

        private void HandleError(string context, Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[CropViewModel Error] {context}: {ex.Message}");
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
                CropApplied = null;
                CropCancelled = null;
                
                // Reset state
                _isActive = false;
                _x = 0;
                _y = 0;
                _width = 0;
                _height = 0;
            }

            _disposed = true;
        }

        ~CropViewModel()
        {
            Dispose(false);
        }

        #endregion
    }
}   