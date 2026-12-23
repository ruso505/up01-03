using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Kontur
{
    public class CalcResult
    {
        public bool Accepted { get; set; }
        public string Phrase { get; set; } = "";
        public string HistoryLine { get; set; } = "";
    }

    public static class SmetyCalculator
    {
        private const string Title = "Строка сметы";
        private const string Reject = "Ввод не принят";

        // Цены и коэффициент — только в файле расчёта
        private const decimal HighFactor = 2m;

        private static readonly Dictionary<string, decimal> Rates = new Dictionary<string, decimal>
        {
            { "Кладка",            2800m },
            { "Монолит",           4500m },
            { "Кровля",            1900m },
            { "Фасад",             3200m },
            { "Благоустройство",    900m }
        };

        private static readonly string HistoryPath =
            Path.Combine(AppContext.BaseDirectory, "history.txt");
        private static readonly string JournalPath =
            Path.Combine(AppContext.BaseDirectory, "journal.txt");

        public static void WriteJournal(string level, string message)
        {
            try
            {
                string line = $"[{level}] {message}";
                File.AppendAllText(JournalPath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static CalcResult Process(string work, string volumeRaw, string note, string employee)
        {
            string time = DateTime.Now.ToString("HH:mm");

            // Проверка работы
            if (!Rates.TryGetValue(work, out decimal rate))
                return RejectResult(time, employee, work, volumeRaw, note);

            // Проверка объёма
            string clean = volumeRaw.Replace(" ", "")
                                    .Replace("\u00A0", "")
                                    .Replace(",", ".");

            if (!decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal volume)
                || volume <= 0m)
                return RejectResult(time, employee, work, volumeRaw, note);

            // Проверка пометки
            if (note != "обычно" && note != "высотные")
                return RejectResult(time, employee, work, volumeRaw, note);

            if (note == "высотные")
                rate *= HighFactor;

            decimal sum = volume * rate;
            string phrase = $"{Title}: {Money(sum)}";
            string historyLine = $"{time}, {employee}, {work}, {volumeRaw}, {note} — {phrase}";

            try
            {
                File.AppendAllText(HistoryPath, historyLine + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
            }

            WriteJournal("INFO", historyLine);

            return new CalcResult
            {
                Accepted = true,
                Phrase = phrase,
                HistoryLine = historyLine
            };
        }

        private static CalcResult RejectResult(string time, string employee,
            string work, string volumeRaw, string note)
        {
            WriteJournal("ERROR", $"{time}, {employee}, {work}, {volumeRaw}, {note} — {Reject}");
            return new CalcResult
            {
                Accepted = false,
                Phrase = Reject
            };
        }

        public static void WriteClearInfo(string employee)
        {
            string time = DateTime.Now.ToString("HH:mm");
            WriteJournal("INFO", $"{time}, {employee}, Очистка истории");
        }

        private static string Money(decimal value)
        {
            if (value == decimal.Truncate(value))
                return ((long)value).ToString(CultureInfo.InvariantCulture);
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}