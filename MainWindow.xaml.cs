using System;
using System.Windows;
using System.Windows.Threading;

namespace GreenhouseIrrigationAIS
{
    public partial class MainWindow : Window
    {
        private readonly IrrigationSystem _system = new IrrigationSystem();
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };

        public MainWindow()
        {
            InitializeComponent();
            DataContext = _system;
            _timer.Tick += (s, e) => { _system.Tick(0.25); DataContext = null; DataContext = _system; };
            _timer.Start();
        }

        private void BtnTime_Click(object sender, RoutedEventArgs e)
        {
            if (TimeSpan.TryParse(TxtTime.Text, out TimeSpan t) && t.TotalDays < 1 && t.TotalSeconds >= 0)
                _system.SetTime(t);
        }

        private void BtnOpenLog_Click(object sender, RoutedEventArgs e) => new LogWindow(_system).Show();
    }
}
