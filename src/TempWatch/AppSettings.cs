using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace TempWatch
{
    internal sealed class AppSettings
    {
        public int IntervalMs = 2000;
        public bool AutoLog = true;
        private static string resolvedDataFolder;

        private static string Folder
        {
            get
            {
                if (!string.IsNullOrEmpty(resolvedDataFolder)) return resolvedDataFolder;
                string local = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TempWatch");
                try
                {
                    Directory.CreateDirectory(local);
                    string probe = Path.Combine(local, ".write-test");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    resolvedDataFolder = local;
                    return resolvedDataFolder;
                }
                catch { }

                string portable = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
                try
                {
                    Directory.CreateDirectory(portable);
                    string probe = Path.Combine(portable, ".write-test");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    resolvedDataFolder = portable;
                    return resolvedDataFolder;
                }
                catch { }

                string temp = Path.Combine(Path.GetTempPath(), "TempWatch");
                try { Directory.CreateDirectory(temp); }
                catch { }
                resolvedDataFolder = temp;
                return resolvedDataFolder;
            }
        }

        public static string DataFolder
        {
            get
            {
                string path = Folder;
                return path;
            }
        }

        public static string LogFolder
        {
            get
            {
                string path = Path.Combine(DataFolder, "logs");
                try { Directory.CreateDirectory(path); }
                catch { }
                return path;
            }
        }

        private static string FilePath
        {
            get { return Path.Combine(DataFolder, "settings.ini"); }
        }

        public static AppSettings Load()
        {
            AppSettings result = new AppSettings();
            try
            {
                if (!File.Exists(FilePath)) return result;
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int split = line.IndexOf('=');
                    if (split <= 0) continue;
                    string key = line.Substring(0, split).Trim();
                    string value = line.Substring(split + 1).Trim();
                    if (string.Equals(key, "intervalMs", StringComparison.OrdinalIgnoreCase))
                    {
                        int interval;
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out interval))
                            result.IntervalMs = Math.Max(1000, Math.Min(10000, interval));
                    }
                    else if (string.Equals(key, "autoLog", StringComparison.OrdinalIgnoreCase))
                    {
                        result.AutoLog = value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
                    }
                }
                int[] allowedIntervals = new int[] { 1000, 2000, 5000, 10000 };
                if (Array.IndexOf(allowedIntervals, result.IntervalMs) < 0)
                {
                    result.IntervalMs = 2000;
                }
            }
            catch { }
            return result;
        }

        public void Save()
        {
            try
            {
                StringBuilder text = new StringBuilder();
                text.AppendLine("# TempWatch settings");
                text.AppendLine("intervalMs=" + IntervalMs.ToString(CultureInfo.InvariantCulture));
                text.AppendLine("autoLog=" + (AutoLog ? "1" : "0"));
                File.WriteAllText(FilePath, text.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    internal sealed class CsvLogger
    {
        private DateTime lastTimestamp = DateTime.MinValue;
        private string activeFile = "";

        public bool Enabled;
        public string LastError;

        public void Write(Snapshot snapshot)
        {
            if (!Enabled || snapshot == null || snapshot.Timestamp == lastTimestamp) return;
            try
            {
                string file = Path.Combine(AppSettings.LogFolder,
                    "tempwatch_" + snapshot.Timestamp.ToString("yyyyMMdd") + ".csv");
                bool newFile = !File.Exists(file) || new FileInfo(file).Length == 0;
                activeFile = file;
                using (StreamWriter writer = new StreamWriter(file, true, new UTF8Encoding(true)))
                {
                    if (newFile)
                    {
                        writer.WriteLine("时间,CPU (°C),GPU (°C),主板 (°C),硬盘 (°C),内存 (°C),电池 (°C)");
                    }
                    writer.WriteLine(string.Join(",",
                        snapshot.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                        Cell(snapshot.GetCategory(Categories.Cpu)),
                        Cell(snapshot.GetCategory(Categories.Gpu)),
                        Cell(snapshot.GetCategory(Categories.Motherboard)),
                        Cell(snapshot.GetCategory(Categories.Storage)),
                        Cell(snapshot.GetCategory(Categories.Memory)),
                        Cell(snapshot.GetCategory(Categories.Battery))));
                }
                lastTimestamp = snapshot.Timestamp;
                LastError = null;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }

        private static string Cell(CategoryReading reading)
        {
            if (reading == null || !reading.Value.HasValue) return "";
            return reading.Value.Value.ToString("0.0", CultureInfo.InvariantCulture);
        }

        public string ActiveFile
        {
            get { return activeFile; }
        }
    }
}
