using System.Windows;
using TwitchCategorySwitcher.ViewModels;

namespace TwitchCategorySwitcher;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
