using System.Windows;

namespace GreenhouseIrrigationAIS
{
    public partial class LogWindow : Window
    {
        public LogWindow(IrrigationSystem system)
        {
            InitializeComponent();
            DataContext = system;
        }
    }
}
