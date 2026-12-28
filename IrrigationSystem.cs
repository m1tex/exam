using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;

namespace GreenhouseIrrigationAIS
{
    public class OpcRecord
    {
        public string Time { get; set; }
        public string Variable { get; set; }
        public string Moisture { get; set; }
        public string Water { get; set; }
        public string Fertilizer { get; set; }
    }

    public class IrrigationSystem
    {
        private readonly string[] _days = { "Понедельник (нечетный)", "Вторник (четный)", "Среда (нечетный)", "Четверг (четный)", "Пятница (нечетный)", "Суббота (четный)", "Воскресенье (нечетный)" };
        public TimeSpan Time { get; private set; } = new TimeSpan(00, 00, 00);
        public int DayIndex { get; set; }
        public double Moisture { get; set; } = 35.0;

        public bool IsDripOn { get; private set; }
        public bool IsOrosOn { get; private set; }
        public bool IsFertilizerOn { get; private set; }
        public bool IsAlarm => Moisture >= 45.0;

        public string ClockText => Time.ToString(@"hh\:mm\:ss");
        public string DayTitle => _days[DayIndex];
        public string ActiveText => IsAlarm ? "ВНИМАНИЕ: Влажность 45%! Поливы остановлены."
            : $"Полив: {(IsDripOn ? "ВКЛ" : "ВЫКЛ")}\nОрошение: {(IsOrosOn ? "ВКЛ" : "ВЫКЛ")}\nУдобрения: {(IsFertilizerOn ? "ВКЛ" : "ВЫКЛ")}";

        public ObservableCollection<OpcRecord> Logs { get; } = new ObservableCollection<OpcRecord>();

        private double _sessionWaterLiters = 0;
        private int _lastLogged10MinSlot = -1;

        public IrrigationSystem() => Evaluate();

        public void Tick(double sec)
        {
            Time = Time.Add(TimeSpan.FromSeconds(sec));
            if (Time.TotalDays >= 1) { Time = Time.Subtract(TimeSpan.FromDays(1)); DayIndex = (DayIndex + 1) % 7; }

            if (IsDripOn || IsOrosOn)
            {
                Moisture = Math.Min(60.0, Moisture + sec * 0.15);
                _sessionWaterLiters += (sec / 60.0) * (IsDripOn ? 12.0 : 20.0);
            }
            else
            {
                Moisture = Math.Max(10.0, Moisture - sec * 0.05);
            }

            Evaluate();
        }

        public void SetTime(TimeSpan t) { Time = t; _lastLogged10MinSlot = -1; Evaluate(); }

        private void Evaluate()
        {
            int h = Time.Hours, m = Time.Minutes;

            // Плановый замер влажности почвы ровно раз в 10 минут (00, 10, 20, 30, 40, 50 мин)
            int slot10Min = h * 6 + (m / 10);
            if (m % 10 == 0 && slot10Min != _lastLogged10MinSlot)
            {
                _lastLogged10MinSlot = slot10Min;
                LogMeasurement("Him_Gnd", "-", "-");
            }

            bool odd = (DayIndex + 1) % 2 != 0;

            bool oros = !IsAlarm && h == 6 && m < 7;
            bool fert = !IsAlarm && odd && h == 7 && m < 10;
            bool drip = !IsAlarm && ((h >= 12 && h <= 17 && m < 10) || fert);

            if (IsFertilizerOn != fert)
            {
                IsFertilizerOn = fert;
                if (fert) LogMeasurement("Dozator_ud_1", "-", "Внесено: жидкое, 1,5 л");
            }

            if (IsDripOn != drip)
            {
                IsDripOn = drip;
                if (!drip && _sessionWaterLiters > 0)
                {
                    LogMeasurement("Rash_vody", $"{_sessionWaterLiters:F1} л", "-");
                    _sessionWaterLiters = 0;
                }
            }

            if (IsOrosOn != oros)
            {
                IsOrosOn = oros;
                if (!oros && _sessionWaterLiters > 0)
                {
                    LogMeasurement("Rash_vody", $"{_sessionWaterLiters:F1} л", "-");
                    _sessionWaterLiters = 0;
                }
            }
        }

        private void LogMeasurement(string varName, string waterLiters, string fertilizerInfo)
        {
            string t = $"{DayTitle}, {ClockText}";
            string moistStr = $"{Moisture:F1} %";

            Logs.Insert(0, new OpcRecord
            {
                Time = t,
                Variable = varName,
                Moisture = moistStr,
                Water = waterLiters,
                Fertilizer = fertilizerInfo
            });

            string filePath = "OpcLog_Auto.csv";
            if (!File.Exists(filePath))
                File.WriteAllText(filePath, "Время замера;Переменная ОРС;Влажность почвы (%);Расход воды (л);Удобрения (вид и кол-во)\r\n", new UTF8Encoding(true));

            File.AppendAllText(filePath, $"{t};{varName};{moistStr};{waterLiters};{fertilizerInfo}\r\n", new UTF8Encoding(true));
        }
    }
}
