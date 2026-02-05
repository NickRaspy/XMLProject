using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using XMLProject.ViewModel;

namespace XMLProject;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = App.Services.GetRequiredService<MainViewModel>();
    }
}
