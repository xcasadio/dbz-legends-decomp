using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DbzLegendsGame.Battle.Hud;

/// <summary>A model a screen binds to. It notifies only the values that change.</summary>
public abstract class ObservableModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
