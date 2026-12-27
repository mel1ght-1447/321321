using System;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace GreenhouseSecurity
{
    public partial class MainWindow : Window
    {
        readonly SecuritySystem system = new SecuritySystem();
        readonly DispatcherTimer pollTimer = new DispatcherTimer();
        bool wasPowerBad, wasTempAlarm;

        public MainWindow()
        {
            InitializeComponent();
            EventGrid.ItemsSource = system.Events;

            pollTimer.Interval = TimeSpan.FromMinutes(10);
            pollTimer.Tick += PollTimer_Tick;
            pollTimer.Start();

            system.Poll();
            ShowState();
        }

        void PollTimer_Tick(object sender, EventArgs e)
        {
            system.Poll();
            ShowState();
        }

        void ShowState()
        {
            PowerInfo.Text = "Uss = " + system.Uss + " В\nIss = " + system.Iss + " А\nKp = " + system.Kp.ToString("0.00")
                           + "\nQss_d = " + system.QssD.ToString("0.00") + " кВт·ч";
            if (system.PowerBad) SetStatus(PowerStatus, "АВАРИЯ: местный источник, оповещение руководителей", true);
            else SetStatus(PowerStatus, "Норма", false);

            TempInfo.Text = "Tt_usr = " + system.TtUsr + " °C\nTt_vn = " + system.TtVn + " °C";
            if (system.TempAlarm) SetStatus(AlarmStatus, "АВАРИЯ: световая и звуковая сигнализация", true);
            else SetStatus(AlarmStatus, "Норма", false);

            if (system.CurtainOn) CurtainText.Text = "Тепловая завеса: ВКЛ";
            else CurtainText.Text = "Тепловая завеса: выкл";

            EnergyText.Text = system.EnergyText();

            if ((system.PowerBad && !wasPowerBad) || (system.TempAlarm && !wasTempAlarm))
                SystemSounds.Exclamation.Play();
            wasPowerBad = system.PowerBad;
            wasTempAlarm = system.TempAlarm;
            ShowBanner();
        }

        void SetStatus(TextBlock textBlock, string text, bool alarm)
        {
            textBlock.Text = text;
            if (alarm) textBlock.Foreground = Brushes.Red;
            else textBlock.Foreground = Brushes.Green;
        }

        void ShowBanner()
        {
            string text = "";
            if (system.PowerBad) text = "АВАРИЯ ЭЛЕКТРОПИТАНИЯ — ПИТАНИЕ ОТ МЕСТНОГО ИСТОЧНИКА";
            else if (system.TempAlarm) text = "АВАРИЯ: ТЕМПЕРАТУРА ВНЕ +15…+30 °C";
            else if (system.UvOn) text = "УФ-ОБЛУЧЕНИЕ И CO₂ — ВХОД ТОЛЬКО В СПЕЦ. ОЧКАХ";
            else if (system.GateOpen || system.DoorOpen)
            {
                text = "ВОРОТА ОТКРЫТЫ";
                if (system.CurtainOn) text = text + " — ТЕПЛОВАЯ ЗАВЕСА ВКЛ";
            }
            BannerText.Text = text;
            if (text == "") Banner.Visibility = Visibility.Hidden;
            else Banner.Visibility = Visibility.Visible;
        }

        void UvChanged(object sender, RoutedEventArgs e)
        {
            system.SetUv(UvCheckBox.IsChecked == true);
            ShowState();
        }

        void GateChanged(object sender, RoutedEventArgs e)
        {
            system.GateOpen = GateCheckBox.IsChecked == true;
            system.DoorOpen = DoorCheckBox.IsChecked == true;
            system.Poll();
            ShowState();
        }

        void TryEnter(object sender, RoutedEventArgs e)
        {
            AccessStatus.Text = system.Enter(TabNumber.Text);
        }
    }
}
