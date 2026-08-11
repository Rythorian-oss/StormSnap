using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace StormSnap.ViewModels
{
    /// <summary>
    /// Common base for view models. CommunityToolkit's ObservableObject supplies
    /// the notification implementation used by generated observable properties.
    /// </summary>
    public abstract class ViewModelBase : ObservableObject
    {
        protected bool SetProperty<T>(
            ref T field,
            T value,
            PropertyChangedEventArgs propertyChangedEventArgs)
        {
            if (Equals(field, value)) return false;

            field = value;
            OnPropertyChanged(propertyChangedEventArgs);
            return true;
        }

        protected void NotifyPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            if (!string.IsNullOrEmpty(propertyName))
            {
                OnPropertyChanged(propertyName);
            }
        }
    }
}