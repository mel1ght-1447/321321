using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace GreenhouseSecurity
{
    public class SecuritySystem
    {
        readonly Random random = new Random();
        static readonly string LogPath = Path.Combine(AppContext.BaseDirectory, "events.csv");
        static readonly Encoding LogEncoding = new UTF8Encoding(true);
        bool gateWasOpen;

        public SecuritySystem()
        {
            if (!File.Exists(LogPath) || !File.ReadAllText(LogPath).StartsWith("Код,Время"))
                File.WriteAllText(LogPath, "Код,Время,Табельный номер,Событие" + Environment.NewLine, LogEncoding);
        }

        public double Uss { get; private set; }
        public double Iss { get; private set; }
        public double Kp { get; private set; }
        public double QssD { get; private set; }
        public double TtUsr { get; private set; } = 24;
        public double TtVn { get; private set; }
        public bool UvOn { get; private set; }
        public bool GateOpen { get; set; }
        public bool DoorOpen { get; set; }
        public bool PowerBad { get; private set; }
        public bool TempAlarm { get; private set; }
        public bool CurtainOn { get; private set; }
        public ObservableCollection<EventRecord> Events { get; } = new ObservableCollection<EventRecord>();

        public void Poll()
        {
            bool fault = random.NextDouble() < 0.2;
            if (fault)
            {
                Uss = Math.Round(185 + random.NextDouble() * 10, 1);
                Kp = Math.Round(0.70 + random.NextDouble() * 0.09, 2);
            }
            else
            {
                Uss = Math.Round(210 + random.NextDouble() * 20, 1);
                Kp = Math.Round(0.85 + random.NextDouble() * 0.14, 2);
            }
            Iss = Math.Round(5 + random.NextDouble() * 10, 1);
            QssD = Math.Round(Uss * Iss * Kp / 1000, 2);
            bool powerBad = Uss < 198 || Uss > 242 || Kp < 0.8 || Kp > 0.99;
            if (powerBad && !PowerBad) AddEvent(1, "Питание неудовлетворительное: местный источник, оповещение руководителей");
            if (!powerBad && PowerBad) AddEvent(1, "Электропитание восстановлено");
            PowerBad = powerBad;

            TtUsr = Math.Round(Math.Max(10, Math.Min(36, TtUsr + random.NextDouble() * 4 - 2)), 1);
            TtVn = Math.Round(-10 + random.NextDouble() * 20, 1);
            bool tempAlarm = TtUsr < 15 || TtUsr > 30;
            if (tempAlarm && !TempAlarm) AddEvent(2, "Температура " + TtUsr + " °C вне +15…+30: световая и звуковая сигнализация, оповещение руководителей");
            if (!tempAlarm && TempAlarm) AddEvent(2, "Температура в норме, сигнализация снята");
            TempAlarm = tempAlarm;

            bool open = GateOpen || DoorOpen;
            bool curtain = open && TtVn < 0;
            if (open != gateWasOpen)
            {
                if (open) AddEvent(3, "Ворота/дверь тамбура открыты: транспарант и индикация");
                else AddEvent(3, "Ворота/дверь тамбура закрыты");
            }
            if (curtain != CurtainOn)
            {
                if (curtain) AddEvent(4, "Тепловая завеса ВКЛ (ворота открыты, Tt_vn < 0)");
                else AddEvent(4, "Тепловая завеса выключена");
            }
            gateWasOpen = open;
            CurtainOn = curtain;
        }

        public void SetUv(bool on)
        {
            if (on == UvOn) return;
            UvOn = on;
            if (on) AddEvent(5, "УФ и CO₂ ВКЛ: транспаранты, вход в спец. очках");
            else AddEvent(5, "УФ и CO₂ отключены");
        }

        public string Enter(string tab)
        {
            tab = tab.Trim();
            if (tab == "") return "Введите табельный номер";
            if (UvOn)
            {
                AddEvent(12, "Ограниченный доступ: УФ и CO₂, выдать спец. очки", tab);
                return "Ограниченный доступ: УФ и CO₂, выдать спец. очки";
            }
            AddEvent(11, "Доступ разрешён", tab);
            return "Доступ разрешён";
        }

        public string EnergyText()
        {
            return "Освещение Qsv_d: " + (QssD * 0.4).ToString("0.00") + " кВт·ч\n"
                 + "Обогрев Qtt_d: " + (QssD * 0.3).ToString("0.00") + " кВт·ч\n"
                 + "Полив: " + (QssD * 0.1).ToString("0.00") + " кВт·ч\n"
                 + "УФ и ИК P_ik_uf: " + (QssD * 0.2).ToString("0.00") + " кВт·ч\n"
                 + "ИТОГО Qss_d: " + QssD.ToString("0.00") + " кВт·ч за предыдущий час";
        }

        void AddEvent(int code, string text, string tab = "—")
        {
            var record = new EventRecord(code, DateTime.Now, tab, text);
            Events.Insert(0, record);
            File.AppendAllText(LogPath, record + Environment.NewLine, LogEncoding);
        }
    }
}
