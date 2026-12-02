using CommunityToolkit.Mvvm.ComponentModel;

namespace MediaTrack.Client.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public virtual bool ExtendsUnderStatusBar => false;
}
