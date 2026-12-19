using System.Windows;
using System.Windows.Controls;

namespace ClinicSuite.Shared.UI.Controls;

/// <summary>Shown while <see cref="IsBusy"/> is true; bind it to a command's IsRunning.</summary>
public partial class BusyIndicator : UserControl
{
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(BusyIndicator),
        new PropertyMetadata(false, (d, e) => ((BusyIndicator)d).Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed));

    public BusyIndicator()
    {
        InitializeComponent();
        Visibility = Visibility.Collapsed;
    }

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }
}
