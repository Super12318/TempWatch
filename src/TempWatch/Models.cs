using System;
using System.Collections.Generic;

namespace TempWatch
{
    internal static class Categories
    {
        public const string Cpu = "cpu";
        public const string Gpu = "gpu";
        public const string Motherboard = "motherboard";
        public const string Storage = "storage";
        public const string Memory = "memory";
        public const string Battery = "battery";

        public static readonly string[] Ordered = new string[]
        {
            Cpu, Gpu, Motherboard, Storage, Memory, Battery
        };

        public static string Title(string key)
        {
            switch (key)
            {
                case Cpu: return "处理器";
                case Gpu: return "显卡";
                case Motherboard: return "主板";
                case Storage: return "硬盘";
                case Memory: return "内存";
                case Battery: return "电池";
                default: return "其他";
            }
        }

        public static string English(string key)
        {
            switch (key)
            {
                case Cpu: return "CPU";
                case Gpu: return "GPU";
                case Motherboard: return "MOTHERBOARD";
                case Storage: return "STORAGE";
                case Memory: return "MEMORY";
                case Battery: return "BATTERY";
                default: return "OTHER";
            }
        }
    }

    internal sealed class SensorInfo
    {
        public string Id;
        public string Name;
        public string GroupName;
        public string HardwareName;
        public string HardwareType;
        public string Category;

        public SensorInfo(string id, string name, string groupName, string hardwareName,
            string hardwareType, string category)
        {
            Id = id;
            Name = name;
            GroupName = groupName;
            HardwareName = hardwareName;
            HardwareType = hardwareType;
            Category = category;
        }
    }

    internal sealed class SensorReading
    {
        public SensorInfo Info;
        public float? Value;
        public float? Min;
        public float? Max;
        public double Average;
        public int SampleCount;

        public SensorReading(SensorInfo info, float? value, float? min, float? max,
            double average, int sampleCount)
        {
            Info = info;
            Value = value;
            Min = min;
            Max = max;
            Average = average;
            SampleCount = sampleCount;
        }
    }

    internal sealed class ChartPoint
    {
        public DateTime Time;
        public float? Value;

        public ChartPoint(DateTime time, float? value)
        {
            Time = time;
            Value = value;
        }
    }

    internal sealed class CategoryReading
    {
        public string Key;
        public string Title;
        public string Subtitle;
        public float? Value;
        public float? Min;
        public float? Max;
        public double Average;
        public int SampleCount;
        public List<ChartPoint> History;

        public bool HasValue
        {
            get { return Value.HasValue; }
        }
    }

    internal sealed class Snapshot
    {
        public DateTime Timestamp;
        public List<SensorReading> Sensors;
        public Dictionary<string, CategoryReading> Categories;
        public bool Initialized;
        public string Error;
        public int ValidSensorCount;
        public DateTime SessionStart;

        public Snapshot(DateTime timestamp, List<SensorReading> sensors,
            Dictionary<string, CategoryReading> categories, bool initialized,
            string error, int validSensorCount, DateTime sessionStart)
        {
            Timestamp = timestamp;
            Sensors = sensors;
            Categories = categories;
            Initialized = initialized;
            Error = error;
            ValidSensorCount = validSensorCount;
            SessionStart = sessionStart;
        }

        public CategoryReading GetCategory(string key)
        {
            CategoryReading value;
            if (Categories.TryGetValue(key, out value))
            {
                return value;
            }
            return null;
        }
    }
}
