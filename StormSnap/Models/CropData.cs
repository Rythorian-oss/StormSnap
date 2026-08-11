using System;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace StormSnap.Models
{
    /// <summary>
    /// Represents a rectangular crop region with validation.
    /// Uses CommunityToolkit.Mvvm for boilerplate reduction.
    /// </summary>
    public partial class CropData : ObservableObject, IDisposable
    {
        [ObservableProperty]
        private double _x;

        [ObservableProperty]
        private double _y;

        [ObservableProperty]
        private double _width;

        [ObservableProperty]
        private double _height;

        [ObservableProperty]
        private bool _isActive;

        /// <summary>
        /// Gets whether the crop area is valid.
        /// </summary>
        public bool IsValid => Width > 0 && Height > 0;

        public CropData() { }

        public CropData(double x, double y, double width, double height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        partial void OnWidthChanged(double value) => OnPropertyChanged(nameof(IsValid));
        partial void OnHeightChanged(double value) => OnPropertyChanged(nameof(IsValid));

        public Rect ToRect() => new(X, Y, Width, Height);

        public static CropData FromRect(Rect rect) => new(rect.X, rect.Y, rect.Width, rect.Height);

        public void Dispose() { }
    }
}   