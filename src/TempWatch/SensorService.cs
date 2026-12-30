using System;
using System.Collections.Generic;
using System.Threading;
using LibreHardwareMonitor.Hardware;

namespace TempWatch
{
    internal sealed class SensorService : IDisposable
    {
        private sealed class SensorTrack
        {
            public SensorInfo Info;
            public float? Current;
            public float? Min;
            public float? Max;
            public double Sum;
            public int Count;
            public int MissingScans;
        }

        private sealed class CategoryTrack
        {
            public string Key;
            public string Subtitle;
            public float? Current;
            public float? Min;
            public float? Max;
            public double Sum;
            public int Count;
            public List<ChartPoint> History = new List<ChartPoint>();
        }

        private sealed class Observation
        {
            public SensorInfo Info;
            public float? Value;
        }

        private readonly object gate = new object();
        private readonly AutoResetEvent wake = new AutoResetEvent(false);
        private readonly Dictionary<string, SensorTrack> sensors = new Dictionary<string, SensorTrack>();
        private readonly Dictionary<string, CategoryTrack> categories = new Dictionary<string, CategoryTrack>();
        private DateTime sessionStart = DateTime.Now;

        private Thread thread;
        private volatile bool running;
        private volatile bool paused;
        private volatile int intervalMs = 2000;
        private Computer computer;
        private volatile bool opened;
        private string fatalError;
        private int validSensorCount;
        private DateTime lastScanTime = DateTime.Now;

        public SensorService()
        {
            foreach (string key in Categories.Ordered)
            {
                CategoryTrack track = new CategoryTrack();
                track.Key = key;
                track.Subtitle = "等待传感器";
                categories[key] = track;
            }
        }

        public int IntervalMs
        {
            get { return intervalMs; }
            set
            {
                if (value < 500) value = 500;
                intervalMs = value;
                wake.Set();
            }
        }

        public bool IsRunning
        {
            get { return running; }
        }

        public bool Paused
        {
            get { return paused; }
            set
            {
                paused = value;
                wake.Set();
            }
        }

        public void Start()
        {
            if (running) return;
            running = true;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "TempWatch sensor polling";
            thread.Start();
        }

        public void RefreshNow()
        {
            wake.Set();
        }

        private void Loop()
        {
            while (running)
            {
                if (paused)
                {
                    wake.WaitOne(250);
                    wake.Reset();
                    continue;
                }
                DateTime started = DateTime.Now;
                try
                {
                    if (computer == null)
                    {
                        InitializeHardware();
                    }
                    ScanHardware();
                    fatalError = null;
                }
                catch (Exception ex)
                {
                    fatalError = FriendlyError(ex);
                    CloseHardware();
                    Thread.Sleep(1800);
                }

                int elapsed = (int)(DateTime.Now - started).TotalMilliseconds;
                int wait = intervalMs - elapsed;
                if (wait < 120) wait = 120;
                wake.WaitOne(wait);
                wake.Reset();
            }
            CloseHardware();
        }

        private void InitializeHardware()
        {
            Computer c = new Computer();
            c.IsCpuEnabled = true;
            c.IsGpuEnabled = true;
            c.IsMotherboardEnabled = true;
            c.IsMemoryEnabled = true;
            c.IsStorageEnabled = true;
            c.IsBatteryEnabled = true;
            c.IsControllerEnabled = true;
            c.IsPsuEnabled = true;
            try
            {
                c.Open();
            }
            catch
            {
                try { c.Close(); }
                catch { }
                throw;
            }
            computer = c;
            opened = true;
        }

        private void CloseHardware()
        {
            if (computer != null)
            {
                try { computer.Close(); }
                catch { }
            }
            computer = null;
            opened = false;
        }

        private void ScanHardware()
        {
            List<Observation> found = new List<Observation>();
            foreach (IHardware hardware in computer.Hardware)
            {
                Collect(hardware, null, found);
            }

            DateTime now = DateTime.Now;
            lock (gate)
            {
                HashSet<string> seen = new HashSet<string>();
                foreach (Observation item in found)
                {
                    seen.Add(item.Info.Id);
                    SensorTrack sensor;
                    if (!sensors.TryGetValue(item.Info.Id, out sensor))
                    {
                        sensor = new SensorTrack();
                        sensor.Info = item.Info;
                        sensors[item.Info.Id] = sensor;
                    }
                    sensor.Info = item.Info;
                    sensor.Current = item.Value;
                    sensor.MissingScans = 0;
                    if (item.Value.HasValue)
                    {
                        float value = item.Value.Value;
                        if (!sensor.Min.HasValue || value < sensor.Min.Value) sensor.Min = value;
                        if (!sensor.Max.HasValue || value > sensor.Max.Value) sensor.Max = value;
                        sensor.Sum += value;
                        sensor.Count++;
                    }
                }

                List<string> staleSensors = new List<string>();
                foreach (KeyValuePair<string, SensorTrack> pair in sensors)
                {
                    SensorTrack sensor = pair.Value;
                    if (!seen.Contains(sensor.Info.Id))
                    {
                        sensor.Current = null;
                        sensor.MissingScans++;
                        if (sensor.MissingScans >= 5)
                        {
                            staleSensors.Add(pair.Key);
                        }
                    }
                }
                foreach (string id in staleSensors)
                {
                    sensors.Remove(id);
                }

                UpdateCategories(found, now);
                validSensorCount = 0;
                foreach (Observation item in found)
                {
                    if (item.Value.HasValue) validSensorCount++;
                }
                lastScanTime = now;
            }
        }

        private void Collect(IHardware hardware, string parentName, List<Observation> output)
        {
            try { hardware.Update(); }
            catch { }

            string groupName = string.IsNullOrEmpty(parentName) ? hardware.Name : parentName;
            string category = CategoryFor(hardware.HardwareType);
            ISensor[] temperatureCandidates;
            try { temperatureCandidates = hardware.Sensors; }
            catch { temperatureCandidates = new ISensor[0]; }

            foreach (ISensor sensor in temperatureCandidates)
            {
                if (sensor.SensorType != SensorType.Temperature) continue;
                if (string.IsNullOrEmpty(sensor.Name)) continue;
                if (sensor.Name.IndexOf("Distance to TjMax", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (sensor.Name.IndexOf("TjMax", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                float? value = null;
                try
                {
                    if (sensor.Value.HasValue)
                    {
                        float raw = sensor.Value.Value;
                        if (!float.IsNaN(raw) && !float.IsInfinity(raw) && raw >= -20f && raw <= 150f)
                        {
                            value = raw;
                        }
                    }
                }
                catch { }

                SensorInfo info = new SensorInfo(
                    sensor.Identifier.ToString(),
                    sensor.Name.Trim(),
                    groupName,
                    hardware.Name,
                    hardware.HardwareType.ToString(),
                    category);
                Observation observation = new Observation();
                observation.Info = info;
                observation.Value = value;
                output.Add(observation);
            }

            foreach (IHardware sub in hardware.SubHardware)
            {
                Collect(sub, groupName, output);
            }
        }

        private static string CategoryFor(HardwareType type)
        {
            switch (type)
            {
                case HardwareType.Cpu: return Categories.Cpu;
                case HardwareType.GpuNvidia:
                case HardwareType.GpuAmd:
                case HardwareType.GpuIntel: return Categories.Gpu;
                case HardwareType.Motherboard:
                case HardwareType.SuperIO:
                case HardwareType.EmbeddedController: return Categories.Motherboard;
                case HardwareType.Storage: return Categories.Storage;
                case HardwareType.Memory: return Categories.Memory;
                case HardwareType.Battery: return Categories.Battery;
                default: return "other";
            }
        }

        private void UpdateCategories(List<Observation> found, DateTime now)
        {
            foreach (string key in Categories.Ordered)
            {
                Observation selected = SelectRepresentative(key, found);
                CategoryTrack track;
                if (!categories.TryGetValue(key, out track))
                {
                    track = new CategoryTrack();
                    track.Key = key;
                    categories[key] = track;
                }

                if (selected != null && selected.Value.HasValue)
                {
                    float value = selected.Value.Value;
                    track.Current = value;
                    track.Subtitle = selected.Info.HardwareName;
                    if (!track.Min.HasValue || value < track.Min.Value) track.Min = value;
                    if (!track.Max.HasValue || value > track.Max.Value) track.Max = value;
                    track.Sum += value;
                    track.Count++;
                    track.History.Add(new ChartPoint(now, value));
                }
                else
                {
                    track.Current = null;
                    track.History.Add(new ChartPoint(now, null));
                }

                DateTime cutoff = now.AddMinutes(-30);
                while (track.History.Count > 0 && track.History[0].Time < cutoff)
                {
                    track.History.RemoveAt(0);
                }
            }
        }

        private static Observation SelectRepresentative(string category, List<Observation> found)
        {
            List<Observation> matches = new List<Observation>();
            foreach (Observation item in found)
            {
                if (item.Info.Category == category && item.Value.HasValue)
                {
                    matches.Add(item);
                }
            }
            if (matches.Count == 0) return null;

            if (category == Categories.Cpu)
            {
                string[] preferred = new string[] { "CPU Package", "Core Max", "Core Average", "CPU Core #1" };
                foreach (string wanted in preferred)
                {
                    foreach (Observation item in matches)
                    {
                        if (string.Equals(item.Info.Name, wanted, StringComparison.OrdinalIgnoreCase))
                            return item;
                    }
                }
            }
            else if (category == Categories.Gpu)
            {
                // 优先独立显卡（NVIDIA / AMD），避免在核显与独显同时存在时把核显当成 GPU 主读数。
                string[] discreteTypes = new string[] { "GpuNvidia", "GpuAmd" };
                foreach (string type in discreteTypes)
                {
                    foreach (Observation item in matches)
                    {
                        if (string.Equals(item.Info.Name, "GPU Core", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(item.Info.HardwareType, type, StringComparison.OrdinalIgnoreCase))
                        {
                            return item;
                        }
                    }
                }
                foreach (Observation item in matches)
                {
                    if (string.Equals(item.Info.Name, "GPU Core", StringComparison.OrdinalIgnoreCase))
                        return item;
                }
            }

            Observation hottest = matches[0];
            foreach (Observation item in matches)
            {
                if (item.Value.Value > hottest.Value.Value) hottest = item;
            }
            return hottest;
        }

        public Snapshot GetSnapshot()
        {
            lock (gate)
            {
                List<SensorReading> readings = new List<SensorReading>();
                foreach (SensorTrack track in sensors.Values)
                {
                    double avg = track.Count > 0 ? track.Sum / track.Count : 0.0;
                    readings.Add(new SensorReading(track.Info, track.Current, track.Min, track.Max,
                        avg, track.Count));
                }

                Dictionary<string, CategoryReading> categoryReadings =
                    new Dictionary<string, CategoryReading>();
                foreach (string key in Categories.Ordered)
                {
                    CategoryTrack track = categories[key];
                    CategoryReading reading = new CategoryReading();
                    reading.Key = key;
                    reading.Title = Categories.Title(key);
                    reading.Subtitle = track.Subtitle;
                    reading.Value = track.Current;
                    reading.Min = track.Min;
                    reading.Max = track.Max;
                    reading.Average = track.Count > 0 ? track.Sum / track.Count : 0.0;
                    reading.SampleCount = track.Count;
                    reading.History = new List<ChartPoint>(track.History);
                    categoryReadings[key] = reading;
                }

                return new Snapshot(lastScanTime, readings, categoryReadings,
                    opened, fatalError, validSensorCount, sessionStart);
            }
        }

        public void ResetStatistics()
        {
            lock (gate)
            {
                foreach (SensorTrack track in sensors.Values)
                {
                    track.Min = null;
                    track.Max = null;
                    track.Sum = 0;
                    track.Count = 0;
                }
                foreach (CategoryTrack track in categories.Values)
                {
                    track.Min = null;
                    track.Max = null;
                    track.Sum = 0;
                    track.Count = 0;
                    track.History.Clear();
                }
                sessionStart = DateTime.Now;
            }
        }

        private static string FriendlyError(Exception ex)
        {
            string text = ex.Message;
            if (ex is DllNotFoundException || ex is BadImageFormatException)
            {
                return "传感器组件加载失败，请确认程序文件完整。";
            }
            if (text == null || text.Length == 0) text = ex.GetType().Name;
            return text;
        }

        public void Dispose()
        {
            running = false;
            wake.Set();
            bool stopped = true;
            if (thread != null)
            {
                try { stopped = thread.Join(5000); }
                catch { }
                thread = null;
            }
            if (stopped)
            {
                CloseHardware();
                wake.Close();
            }
        }
    }
}
