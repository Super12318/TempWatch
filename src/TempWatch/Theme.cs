using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TempWatch
{
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(10, 14, 24);
        public static readonly Color Sidebar = Color.FromArgb(13, 19, 32);
        public static readonly Color Surface = Color.FromArgb(18, 25, 41);
        public static readonly Color SurfaceRaised = Color.FromArgb(22, 31, 50);
        public static readonly Color Border = Color.FromArgb(34, 46, 68);
        public static readonly Color BorderSoft = Color.FromArgb(27, 37, 55);
        public static readonly Color TextPrimary = Color.FromArgb(239, 245, 255);
        public static readonly Color TextSecondary = Color.FromArgb(145, 161, 184);
        public static readonly Color TextMuted = Color.FromArgb(93, 108, 130);
        public static readonly Color Accent = Color.FromArgb(69, 190, 255);
        public static readonly Color AccentDeep = Color.FromArgb(45, 124, 246);
        public static readonly Color Green = Color.FromArgb(90, 227, 157);
        public static readonly Color Amber = Color.FromArgb(255, 197, 87);
        public static readonly Color Red = Color.FromArgb(255, 107, 107);
        public static readonly Color Purple = Color.FromArgb(184, 151, 255);

        public static readonly Font BodyFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        public static readonly Font BodyBoldFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        public static readonly Font SmallFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular);
        public static readonly Font SmallBoldFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);
        public static readonly Font TitleFont = new Font("Microsoft YaHei UI", 20F, FontStyle.Bold);
        public static readonly Font SubtitleFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular);
        public static readonly Font NumberFont = new Font("Bahnschrift", 38F, FontStyle.Bold);
        public static readonly Font NumberSmallFont = new Font("Bahnschrift", 20F, FontStyle.Bold);
        public static readonly StringFormat Center = CreateFormat(StringAlignment.Center);
        public static readonly StringFormat Right = CreateFormat(StringAlignment.Far);
        public static readonly StringFormat Left = CreateFormat(StringAlignment.Near);
        public static readonly StringFormat LeftCentered = CreateFormat(StringAlignment.Near);

        private static StringFormat CreateFormat(StringAlignment alignment)
        {
            StringFormat format = new StringFormat();
            format.Alignment = alignment;
            format.LineAlignment = StringAlignment.Center;
            return format;
        }

        public static Color CategoryColor(string key)
        {
            switch (key)
            {
                case Categories.Cpu: return Color.FromArgb(255, 141, 104);
                case Categories.Gpu: return Color.FromArgb(80, 205, 255);
                case Categories.Motherboard: return Color.FromArgb(131, 224, 165);
                case Categories.Storage: return Color.FromArgb(184, 151, 255);
                case Categories.Memory: return Color.FromArgb(255, 202, 112);
                case Categories.Battery: return Color.FromArgb(255, 133, 183);
                default: return Accent;
            }
        }

        public static Color TemperatureColor(float? value)
        {
            if (!value.HasValue) return TextMuted;
            if (value.Value >= 90f) return Red;
            if (value.Value >= 75f) return Amber;
            return Green;
        }

        public static string TemperatureStatus(float? value)
        {
            if (!value.HasValue) return "未就绪";
            if (value.Value >= 90f) return "高温";
            if (value.Value >= 75f) return "偏热";
            return "正常";
        }

        public static string TemperatureText(float? value)
        {
            if (!value.HasValue) return "—";
            return value.Value.ToString("0.0") + "°";
        }

        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float d = radius * 2f;
            path.AddArc(rect.Left, rect.Top, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, RectangleF rect, float radius, Color color)
        {
            using (GraphicsPath path = RoundedRect(rect, radius))
            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillPath(brush, path);
            }
        }

        public static void StrokeRounded(Graphics g, RectangleF rect, float radius, Color color, float width)
        {
            using (GraphicsPath path = RoundedRect(rect, radius))
            using (Pen pen = new Pen(color, width))
            {
                g.DrawPath(pen, path);
            }
        }
    }
}
