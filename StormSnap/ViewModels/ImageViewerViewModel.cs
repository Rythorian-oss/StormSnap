using System;
using System.Windows;
using System.Windows.Input;
using StormSnap.Models;
using StormSnap.Services;

namespace StormSnap.ViewModels
{
    /// <summary>
    /// ViewModel for the ImageViewer control.
    /// Handles zoom, pan, and crop interactions.
    /// </summary>
    public class ImageViewerViewModel : ViewModelBase, IDisposable
    {
        private readonly IImageIOService _imageIOService;
        private bool _disposed;

        // Backing fields
        private double _zoomFactor = 1.0;
        private Point _panOffset;
        private bool _isCropModeActive;

        public ImageViewerViewModel(IImageIOService imageIOService)
        {
            _imageIOService = imageIOService ?? throw new ArgumentNullException(nameof(imageIOService));

            ZoomInCommand = new RelayCommand(ZoomIn, () => ZoomFactor < 10.0);
            ZoomOutCommand = new RelayCommand(ZoomOut, () => ZoomFactor > 0.1);
            ResetViewCommand = new RelayCommand(ResetView);
            ToggleCropCommand = new RelayCommand(ToggleCropMode);
        }

        #region Properties

        public double ZoomFactor
        {
            get => _zoomFactor;
            set { if (SetProperty(ref _zoomFactor, value)) ZoomInCommand.NotifyCanExecuteChanged(); }
        }

        public Point PanOffset
        {
            get => _panOffset;
            set => SetProperty(ref _panOffset, value);
        }

        public bool IsCropModeActive
        {
            get => _isCropModeActive;
            set => SetProperty(ref _isCropModeActive, value);
        }

        #endregion

        #region Commands

        public ICommand ZoomInCommand { get; }
        public ICommand ZoomOutCommand { get; }
        public ICommand ResetViewCommand { get; }
        public ICommand ToggleCropCommand { get; }

        #endregion

        #region Command Implementations

        private void ZoomIn()
        {
            ZoomFactor = Math.Min(10.0, ZoomFactor * 1.2);
        }

        private void ZoomOut()
        {
            ZoomFactor = Math.Max(0.1, ZoomFactor / 1.2);
        }

        private void ResetView()
        {
            ZoomFactor = 1.0;
            PanOffset = new Point(0, 0);
        }

        private void ToggleCropMode()
        {
            IsCropModeActive = !IsCropModeActive;
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    // Cleanup managed resources if needed
                }
                _disposed = true;
            }
        }

        #endregion
    }
}   