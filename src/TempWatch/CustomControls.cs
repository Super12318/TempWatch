using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace TempWatch
{
    internal class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
        }
    }

    internal sealed class RoundedPanel : Panel
    {
        public int Radius = 16;
        public Color FillColor = Theme.Surface;
        public Color BorderColor = Theme.BorderSoft;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Background;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRounded(e.Graphics, rect, Radius, FillColor);
            Theme.StrokeRounded(e.Graphics, rect, Radius, BorderColor, 1f);
            base.OnPaint(e);
        }
    }

    internal sealed class NavButton : Control
    {
        private bool hovered;
        private bool active;
        private readonly string glyph;
        private readonly Font glyphFont = new Font("Segoe MDL2 Assets", 13F, FontStyle.Regular);
        private readonly Font textFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular);
        private readonly Font activeFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);

        public NavButton(string text, string glyph)
        {
            Text = text;
            this.glyph = glyph;
            Height = 46;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = text;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public bool Active
        {
            get { return active; }
            set { active = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color fill = active ? Color.FromArgb(28, 48, 73) :
                (hovered ? Color.FromArgb(22, 32, 49) : Color.Transparent);
            if (fill != Color.Transparent)
            {
                RectangleF rect = new RectangleF(8, 0, Width - 16, Height - 2);
                Theme.FillRounded(g, rect, 10f, fill);
            }

            if (active)
            {
                using (SolidBrush accent = new SolidBrush(Theme.Accent))
                using (GraphicsPath path = Theme.RoundedRect(new RectangleF(8, 12, 3, Height - 26), 1.5f))
                {
                    g.FillPath(accent, path);
                }
            }

            Color iconColor = active ? Theme.Accent : (hovered ? Theme.TextPrimary : Theme.TextSecondary);
            using (SolidBrush iconBrush = new SolidBrush(iconColor))
            using (StringFormat iconFormat = new StringFormat())
            {
                iconFormat.Alignment = StringAlignment.Near;
                iconFormat.LineAlignment = StringAlignment.Center;
                g.DrawString(glyph, glyphFont, iconBrush, new RectangleF(26, 0, 24, Height), iconFormat);
            }

            Color textColor = active ? Theme.TextPrimary : (hovered ? Color.FromArgb(210, 221, 238) : Theme.TextSecondary);
            using (SolidBrush textBrush = new SolidBrush(textColor))
            using (StringFormat format = new StringFormat())
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                g.DrawString(Text, active ? activeFont : textFont, textBrush,
                    new RectangleF(58, 0, Width - 70, Height), format);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                glyphFont.Dispose();
                textFont.Dispose();
                activeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal enum PillKind
    {
        Normal,
        Accent,
        Soft
    }

    internal sealed class PillButton : Control
    {
        private bool hovered;
        private bool pressed;
        private readonly Font font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);

        public PillKind Kind;
        public string IconText;

        public PillButton()
        {
            Height = 34;
            Cursor = Cursors.Hand;
            Kind = PillKind.Normal;
            AccessibleRole = AccessibleRole.PushButton;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill;
            Color border;
            Color text;

            if (Kind == PillKind.Accent)
            {
                fill = pressed ? Color.FromArgb(33, 106, 205) :
                    (hovered ? Color.FromArgb(74, 176, 255) : Theme.AccentDeep);
                border = fill;
                text = Color.White;
            }
            else if (Kind == PillKind.Soft)
            {
                fill = pressed ? Color.FromArgb(32, 52, 76) :
                    (hovered ? Color.FromArgb(30, 48, 70) : Color.FromArgb(24, 38, 57));
                border = Color.FromArgb(42, 65, 92);
                text = Theme.TextPrimary;
            }
            else
            {
                fill = pressed ? Color.FromArgb(28, 39, 58) :
                    (hovered ? Color.FromArgb(28, 39, 58) : Color.FromArgb(19, 27, 43));
                border = hovered ? Color.FromArgb(52, 69, 96) : Theme.Border;
                text = hovered ? Theme.TextPrimary : Theme.TextSecondary;
            }

            Theme.FillRounded(g, rect, Height / 2f, fill);
            Theme.StrokeRounded(g, rect, Height / 2f, border, 1f);

            string label = (IconText == null ? "" : IconText + "  ") + Text;
            using (SolidBrush textBrush = new SolidBrush(text))
            {
                g.DrawString(label, font, textBrush, new RectangleF(0, 0, Width, Height),
                    Centered());
            }
        }

        private static StringFormat Centered()
        {
            return Theme.Center;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) font.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class SummaryCard : Control
    {
        private CategoryReading reading;
        private readonly Font categoryFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
        private readonly Font codeFont = new Font("Bahnschrift", 8F, FontStyle.Bold);
        private readonly Font subtitleFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular);
        private readonly Font smallFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular);
        private readonly Font statusFont = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Bold);
        private readonly Font tempFont = new Font("Bahnschrift", 34F, FontStyle.Bold);

        public SummaryCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            DoubleBuffered = true;
        }

        public void SetReading(CategoryReading value)
        {
            reading = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (LinearGradientBrush bg = new LinearGradientBrush(card,
                Color.FromArgb(23, 32, 51), Color.FromArgb(15, 22, 37), 120f))
            {
                using (GraphicsPath path = Theme.RoundedRect(card, 16f))
                {
                    g.FillPath(bg, path);
                }
            }
            Theme.StrokeRounded(g, card, 16f, Theme.BorderSoft, 1f);

            if (reading == null)
            {
                return;
            }

            Color accent = Theme.CategoryColor(reading.Key);
            float? value = reading.Value;
            string status = Theme.TemperatureStatus(value);
            Color statusColor = Theme.TemperatureColor(value);

            // Category heading
            using (SolidBrush codeBrush = new SolidBrush(accent))
            {
                g.DrawString(Categories.English(reading.Key), codeFont, codeBrush, 20f, 18f);
            }
            using (SolidBrush titleBrush = new SolidBrush(Theme.TextPrimary))
            {
                g.DrawString(reading.Title, categoryFont, titleBrush, 20f, 34f);
            }

            // Status chip
            SizeF statusSize = g.MeasureString(status, statusFont);
            float pillWidth = Math.Max(54f, statusSize.Width + 22f);
            RectangleF pill = new RectangleF(Width - pillWidth - 18f, 18f, pillWidth, 23f);
            Theme.FillRounded(g, pill, 11.5f, Color.FromArgb(26, statusColor));
            using (SolidBrush pillText = new SolidBrush(statusColor))
            {
                g.DrawString(status, statusFont, pillText, pill, Centered());
            }

            // Primary reading
            string main = value.HasValue ? value.Value.ToString("0.0") : "—";
            using (SolidBrush valueBrush = new SolidBrush(value.HasValue ? Theme.TextPrimary : Theme.TextMuted))
            {
                g.DrawString(main, tempFont, valueBrush, 18f, 58f);
            }
            if (value.HasValue)
            {
                using (SolidBrush unitBrush = new SolidBrush(Theme.TextSecondary))
                using (Font unitFont = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold))
                {
                g.DrawString("°C", unitFont, unitBrush, 20f + g.MeasureString(main, tempFont).Width - 2f, 88f);
                }
            }

            string subtitle = reading.Subtitle;
            if (string.IsNullOrEmpty(subtitle)) subtitle = "等待传感器";
            if (subtitle.Length > 30) subtitle = subtitle.Substring(0, 29) + "…";
            using (SolidBrush subtitleBrush = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString(subtitle, subtitleFont, subtitleBrush, 21f, 130f);
            }

            // Sparkline
            RectangleF chartArea = new RectangleF(20f, 154f, Width - 40f, Math.Max(20f, Height - 194f));
            DrawSparkline(g, chartArea, reading.History, accent);

            // Bottom stats
            string stats;
            if (value.HasValue)
            {
                stats = string.Format("最低 {0:0.0}°    最高 {1:0.0}°    平均 {2:0.0}°",
                    reading.Min.HasValue ? reading.Min.Value : value.Value,
                    reading.Max.HasValue ? reading.Max.Value : value.Value,
                    reading.Average);
            }
            else
            {
                stats = "需要管理员权限或传感器驱动支持";
            }
            using (SolidBrush statsBrush = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString(stats, smallFont, statsBrush, 20f, Height - 25f);
            }
        }

        private static void DrawSparkline(Graphics g, RectangleF area, List<ChartPoint> points, Color color)
        {
            if (points == null || points.Count < 2 || area.Width < 10 || area.Height < 5) return;
            int start = Math.Max(0, points.Count - 120);
            List<PointF> valid = new List<PointF>();
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = start; i < points.Count; i++)
            {
                if (points[i].Value.HasValue)
                {
                    if (points[i].Value.Value < min) min = points[i].Value.Value;
                    if (points[i].Value.Value > max) max = points[i].Value.Value;
                }
            }
            if (min == float.MaxValue) return;
            if (max - min < 6f)
            {
                float mid = (max + min) / 2f;
                min = mid - 3f;
                max = mid + 3f;
            }

            float xStep = area.Width / Math.Max(1, points.Count - start - 1);
            int index = 0;
            for (int i = start; i < points.Count; i++, index++)
            {
                if (!points[i].Value.HasValue) continue;
                float x = area.Left + index * xStep;
                float y = area.Bottom - ((points[i].Value.Value - min) / (max - min)) * area.Height;
                valid.Add(new PointF(x, y));
            }
            if (valid.Count < 2) return;

            using (GraphicsPath fill = new GraphicsPath())
            {
                fill.AddLines(valid.ToArray());
                fill.AddLine(valid[valid.Count - 1].X, area.Bottom, valid[0].X, area.Bottom);
                fill.CloseFigure();
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new RectangleF(area.Left, area.Top, area.Width, area.Height),
                    Color.FromArgb(58, color), Color.FromArgb(0, color), 90f))
                {
                    g.FillPath(brush, fill);
                }
            }
            using (Pen pen = new Pen(color, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                g.DrawLines(pen, valid.ToArray());
            }
            PointF last = valid[valid.Count - 1];
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(55, color)))
            {
                g.FillEllipse(glow, last.X - 5f, last.Y - 5f, 10f, 10f);
            }
            using (SolidBrush dot = new SolidBrush(color))
            {
                g.FillEllipse(dot, last.X - 2.5f, last.Y - 2.5f, 5f, 5f);
            }
        }

        private static StringFormat Centered()
        {
            return Theme.Center;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                categoryFont.Dispose();
                codeFont.Dispose();
                subtitleFont.Dispose();
                smallFont.Dispose();
                statusFont.Dispose();
                tempFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal enum BannerTone
    {
        Normal,
        Warning,
        Error
    }

    internal sealed class StatusBanner : Control
    {
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold);
        private readonly Font detailFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
        private readonly Font actionFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
        private bool hovered;

        public string TitleText;
        public string DetailText;
        public string ActionText;
        public BannerTone Tone;

        public event EventHandler ActionClick;

        public StatusBanner()
        {
            Height = 66;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Tone = BannerTone.Normal;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool now = ActionRect().Contains(e.Location);
            if (now != hovered)
            {
                hovered = now;
                Cursor = now ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (ActionRect().Contains(e.Location) && !string.IsNullOrEmpty(ActionText))
            {
                if (ActionClick != null) ActionClick(this, EventArgs.Empty);
            }
            base.OnMouseClick(e);
        }

        private RectangleF ActionRect()
        {
            return new RectangleF(Width - 142f, 17f, 122f, 32f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color accent = Tone == BannerTone.Error ? Theme.Red :
                (Tone == BannerTone.Warning ? Theme.Amber : Theme.Green);
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRounded(g, rect, 12f, Color.FromArgb(18, accent));
            Theme.StrokeRounded(g, rect, 12f, Color.FromArgb(46, accent), 1f);

            // Icon
            RectangleF icon = new RectangleF(18f, 17f, 32f, 32f);
            Theme.FillRounded(g, icon, 16f, Color.FromArgb(38, accent));
            using (Font iconFont = new Font("Segoe MDL2 Assets", 12F, FontStyle.Regular))
            using (SolidBrush iconBrush = new SolidBrush(accent))
            {
                string glyph = Tone == BannerTone.Normal ? "\uE73E" :
                    (Tone == BannerTone.Warning ? "\uE7BA" : "\uEA39");
                g.DrawString(glyph, iconFont, iconBrush, icon, Centered());
            }

            using (SolidBrush titleBrush = new SolidBrush(Theme.TextPrimary))
            {
                g.DrawString(TitleText, titleFont, titleBrush, 62f, 12f);
            }
            using (SolidBrush detailBrush = new SolidBrush(Theme.TextSecondary))
            {
                g.DrawString(DetailText, detailFont, detailBrush, 62f, 35f);
            }

            if (!string.IsNullOrEmpty(ActionText))
            {
                RectangleF button = ActionRect();
                Color fill = hovered ? Color.FromArgb(46, accent) : Color.FromArgb(30, accent);
                Theme.FillRounded(g, button, 8f, fill);
                Theme.StrokeRounded(g, button, 8f, Color.FromArgb(80, accent), 1f);
                using (SolidBrush actionBrush = new SolidBrush(accent))
                {
                    g.DrawString(ActionText, actionFont, actionBrush, button, Centered());
                }
            }
        }

        private static StringFormat Centered()
        {
            return Theme.Center;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                detailFont.Dispose();
                actionFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class SensorGroupView : Control
    {
        private List<SensorReading> readings = new List<SensorReading>();
        private string groupName = "";
        private string hardwareType = "";
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        private readonly Font metaFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular);
        private readonly Font rowFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular);
        private readonly Font valueFont = new Font("Bahnschrift", 10F, FontStyle.Bold);
        private readonly Font statusFont = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular);

        public SensorGroupView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void SetReadings(string group, string type, List<SensorReading> data)
        {
            groupName = group;
            hardwareType = type;
            readings = data;
            int rows = 0;
            foreach (SensorReading r in readings)
            {
                if (r.Value.HasValue) rows++;
            }
            if (rows == 0) rows = 1;
            Height = 58 + rows * 36 + 10;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRounded(g, card, 14f, Theme.Surface);
            Theme.StrokeRounded(g, card, 14f, Theme.BorderSoft, 1f);

            float? hottest = null;
            foreach (SensorReading reading in readings)
            {
                if (reading.Value.HasValue && (!hottest.HasValue || reading.Value.Value > hottest.Value))
                    hottest = reading.Value;
            }

            Color accent = Theme.CategoryColor(CategoryFromType(hardwareType));
            RectangleF iconRect = new RectangleF(18f, 16f, 30f, 30f);
            Theme.FillRounded(g, iconRect, 8f, Color.FromArgb(26, accent));
            using (Font iconFont = new Font("Segoe MDL2 Assets", 12F, FontStyle.Regular))
            using (SolidBrush iconBrush = new SolidBrush(accent))
            {
                g.DrawString("\uE950", iconFont, iconBrush, iconRect, Centered());
            }

            using (SolidBrush titleBrush = new SolidBrush(Theme.TextPrimary))
            {
                g.DrawString(groupName, titleFont, titleBrush, 58f, 12f);
            }

            string meta = hardwareType + "  ·  " + readings.Count + " 个温度传感器";
            if (hottest.HasValue) meta += "  ·  最高 " + hottest.Value.ToString("0.0") + "°C";
            using (SolidBrush metaBrush = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString(meta, metaFont, metaBrush, 59f, 32f);
            }

            int y = 56;
            bool any = false;
            foreach (SensorReading reading in readings)
            {
                if (!reading.Value.HasValue) continue;
                any = true;
                DrawRow(g, reading, y);
                y += 36;
            }

            if (!any)
            {
                using (SolidBrush emptyBrush = new SolidBrush(Theme.TextMuted))
                {
                    g.DrawString("此设备暂无可读温度。请安装 PawnIO 传感器驱动并以管理员身份运行。",
                        rowFont, emptyBrush, 20f, y + 8f);
                }
            }
        }

        private void DrawRow(Graphics g, SensorReading reading, int y)
        {
            float left = 22f;
            float nameWidth = Math.Min(230f, Width * 0.30f);
            float tempRight = Width - 170f;
            float statusLeft = Width - 68f;
            float barLeft = left + nameWidth + 18f;
            float barWidth = Math.Max(40f, tempRight - barLeft - 30f);

            Color color = Theme.TemperatureColor(reading.Value);
            using (SolidBrush dot = new SolidBrush(color))
            {
                g.FillEllipse(dot, left, y + 14f, 6f, 6f);
            }

            string name = reading.Info.Name;
            if (name.Length > 28) name = name.Substring(0, 27) + "…";
            using (SolidBrush nameBrush = new SolidBrush(Color.FromArgb(210, 222, 240)))
            {
                g.DrawString(name, rowFont, nameBrush, left + 14f, y + 9f);
            }

            RectangleF track = new RectangleF(barLeft, y + 16f, barWidth, 4f);
            Theme.FillRounded(g, track, 2f, Color.FromArgb(32, 45, 64));
            float percent = Math.Max(0f, Math.Min(1f, (reading.Value.Value - 20f) / 80f));
            if (percent > 0.02f)
            {
                RectangleF fill = new RectangleF(track.Left, track.Top, track.Width * percent, track.Height);
                using (LinearGradientBrush brush = new LinearGradientBrush(fill,
                    Color.FromArgb(170, color), color, 0f))
                {
                    using (GraphicsPath path = Theme.RoundedRect(fill, 2f))
                    {
                        g.FillPath(brush, path);
                    }
                }
            }

            using (SolidBrush valueBrush = new SolidBrush(color))
            using (StringFormat right = new StringFormat())
            {
                right.Alignment = StringAlignment.Far;
                right.LineAlignment = StringAlignment.Center;
                g.DrawString(reading.Value.Value.ToString("0.0") + "°", valueFont, valueBrush,
                    new RectangleF(tempRight, y, 62f, 36f), right);
            }

            using (SolidBrush statusBrush = new SolidBrush(Color.FromArgb(180, color)))
            {
                g.DrawString(Theme.TemperatureStatus(reading.Value), statusFont, statusBrush,
                    new RectangleF(statusLeft, y, 62f, 36f), CenteredLeft());
            }
        }

        private int CountValid()
        {
            int count = 0;
            foreach (SensorReading reading in readings)
            {
                if (reading.Value.HasValue) count++;
            }
            return count;
        }

        private static string CategoryFromType(string type)
        {
            string t = type.ToLowerInvariant();
            if (t.Contains("cpu")) return Categories.Cpu;
            if (t.Contains("gpu")) return Categories.Gpu;
            if (t.Contains("storage")) return Categories.Storage;
            if (t.Contains("memory")) return Categories.Memory;
            if (t.Contains("battery")) return Categories.Battery;
            return Categories.Motherboard;
        }

        private static StringFormat Centered()
        {
            return Theme.Center;
        }

        private static StringFormat CenteredLeft()
        {
            return Theme.LeftCentered;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                metaFont.Dispose();
                rowFont.Dispose();
                valueFont.Dispose();
                statusFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class HistoryChart : Control
    {
        private Snapshot snapshot;
        private int rangeMinutes = 15;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
        private readonly Font smallFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular);
        private readonly Font legendFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);

        public int RangeMinutes
        {
            get { return rangeMinutes; }
            set { rangeMinutes = value; Invalidate(); }
        }

        public HistoryChart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void SetSnapshot(Snapshot value)
        {
            snapshot = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRounded(g, card, 16f, Theme.Surface);
            Theme.StrokeRounded(g, card, 16f, Theme.BorderSoft, 1f);

            using (SolidBrush titleBrush = new SolidBrush(Theme.TextPrimary))
            {
                g.DrawString("温度趋势", titleFont, titleBrush, 20f, 14f);
            }
            using (SolidBrush subBrush = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString("最近 " + rangeMinutes + " 分钟 · 实时采样", smallFont, subBrush, 20f, 42f);
            }

            DrawLegend(g);

            RectangleF plot = new RectangleF(52f, 72f, Math.Max(80f, Width - 78f), Math.Max(80f, Height - 114f));
            float yMax = 100f;
            if (snapshot != null)
            {
                foreach (string key in Categories.Ordered)
                {
                    CategoryReading reading = snapshot.GetCategory(key);
                    if (reading == null) continue;
                    foreach (ChartPoint point in reading.History)
                    {
                        if (point.Value.HasValue && point.Value.Value > yMax) yMax = 105f;
                    }
                }
            }
            float yMin = 20f;

            using (Pen grid = new Pen(Color.FromArgb(31, 43, 61), 1f))
            {
                for (int temp = 20; temp <= (int)yMax; temp += 10)
                {
                    float y = plot.Bottom - ((temp - yMin) / (yMax - yMin)) * plot.Height;
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    using (SolidBrush label = new SolidBrush(Theme.TextMuted))
                    {
                        g.DrawString(temp + "°", smallFont, label, 16f, y - 7f);
                    }
                }
            }

            DateTime now = snapshot == null ? DateTime.Now : snapshot.Timestamp;
            DateTime start = now.AddMinutes(-rangeMinutes);
            using (Pen timeGrid = new Pen(Color.FromArgb(22, 32, 48), 1f))
            {
                for (int i = 0; i <= 4; i++)
                {
                    float x = plot.Left + plot.Width * i / 4f;
                    g.DrawLine(timeGrid, x, plot.Top, x, plot.Bottom);
                    DateTime t = start.AddSeconds(rangeMinutes * 60.0 * i / 4.0);
                    string label = t.ToString("HH:mm");
                    SizeF size = g.MeasureString(label, smallFont);
                    using (SolidBrush b = new SolidBrush(Theme.TextMuted))
                    {
                        g.DrawString(label, smallFont, b, x - size.Width / 2f, plot.Bottom + 8f);
                    }
                }
            }

            if (snapshot == null)
            {
                DrawEmpty(g, plot);
                return;
            }

            bool anyLine = false;
            foreach (string key in Categories.Ordered)
            {
                CategoryReading reading = snapshot.GetCategory(key);
                if (reading == null || reading.History == null) continue;
                List<PointF> segment = new List<PointF>();
                Color color = Theme.CategoryColor(key);
                for (int i = 0; i < reading.History.Count; i++)
                {
                    ChartPoint point = reading.History[i];
                    if (!point.Value.HasValue || point.Time < start)
                    {
                        if (segment.Count >= 2) DrawSegment(g, segment, color);
                        segment = new List<PointF>();
                        continue;
                    }
                    float x = plot.Left + (float)((point.Time - start).TotalSeconds / (rangeMinutes * 60.0)) * plot.Width;
                    float y = plot.Bottom - ((point.Value.Value - yMin) / (yMax - yMin)) * plot.Height;
                    if (y < plot.Top) y = plot.Top;
                    if (y > plot.Bottom) y = plot.Bottom;
                    segment.Add(new PointF(x, y));
                    anyLine = true;
                }
                if (segment.Count >= 2) DrawSegment(g, segment, color);
            }

            if (!anyLine)
            {
                DrawEmpty(g, plot);
            }
        }

        private void DrawLegend(Graphics g)
        {
            float x = Width - 20f;
            for (int i = Categories.Ordered.Length - 1; i >= 0; i--)
            {
                string key = Categories.Ordered[i];
                CategoryReading reading = snapshot == null ? null : snapshot.GetCategory(key);
                if (reading == null) continue;
                string text = reading.Title + " " + Theme.TemperatureText(reading.Value);
                SizeF size = g.MeasureString(text, legendFont);
                float itemWidth = size.Width + 24f;
                x -= itemWidth;
                Color color = Theme.CategoryColor(key);
                using (Pen line = new Pen(color, 2f))
                {
                    g.DrawLine(line, x, 23f, x + 12f, 23f);
                }
                using (SolidBrush textBrush = new SolidBrush(Theme.TextSecondary))
                {
                    g.DrawString(text, legendFont, textBrush, x + 17f, 16f);
                }
                x -= 14f;
            }
        }

        private static void DrawSegment(Graphics g, List<PointF> segment, Color color)
        {
            using (Pen glow = new Pen(Color.FromArgb(30, color), 5f))
            {
                glow.LineJoin = LineJoin.Round;
                g.DrawLines(glow, segment.ToArray());
            }
            using (Pen pen = new Pen(color, 2f))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, segment.ToArray());
            }
        }

        private void DrawEmpty(Graphics g, RectangleF plot)
        {
            using (SolidBrush brush = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString("正在积累温度数据…", smallFont, brush,
                    new RectangleF(plot.Left, plot.Top + plot.Height / 2f - 10f, plot.Width, 24f), Centered());
            }
        }

        private static StringFormat Centered()
        {
            return Theme.Center;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                smallFont.Dispose();
                legendFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class StatsTable : Control
    {
        private Snapshot snapshot;
        private readonly Font titleFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
        private readonly Font headerFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Bold);
        private readonly Font bodyFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        private readonly Font numberFont = new Font("Bahnschrift", 9.5F, FontStyle.Bold);

        public StatsTable()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public void SetSnapshot(Snapshot value)
        {
            snapshot = value;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            RectangleF card = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRounded(g, card, 16f, Theme.Surface);
            Theme.StrokeRounded(g, card, 16f, Theme.BorderSoft, 1f);

            using (SolidBrush brush = new SolidBrush(Theme.TextPrimary))
            {
                g.DrawString("本次统计", titleFont, brush, 20f, 14f);
            }
            using (SolidBrush brush = new SolidBrush(Theme.TextMuted))
            {
                g.DrawString("自启动以来的最低 / 平均 / 最高温度", Theme.SmallFont, brush, 20f, 37f);
            }

            string[] columns = new string[] { "部件", "当前", "最低", "平均", "最高", "状态" };
            float[] widths = new float[] { 0.30f, 0.14f, 0.14f, 0.14f, 0.14f, 0.14f };
            float x = 20f;
            float headerY = 66f;
            float colWidth = Width - 40f;
            for (int i = 0; i < columns.Length; i++)
            {
                float w = colWidth * widths[i];
                using (SolidBrush brush = new SolidBrush(Theme.TextMuted))
                {
                    g.DrawString(columns[i], headerFont, brush,
                        new RectangleF(x, headerY, w, 20f), i == 0 ? AlignLeft() : AlignRight());
                }
                x += w;
            }

            float rowY = headerY + 28f;
            float rowHeight = Math.Max(28f, (Height - rowY - 16f) / 6f);
            foreach (string key in Categories.Ordered)
            {
                CategoryReading reading = snapshot == null ? null : snapshot.GetCategory(key);
                Color color = Theme.CategoryColor(key);
                using (SolidBrush dot = new SolidBrush(color))
                {
                    g.FillEllipse(dot, 20f, rowY + rowHeight / 2f - 3f, 6f, 6f);
                }
                using (SolidBrush brush = new SolidBrush(Theme.TextPrimary))
                {
                    g.DrawString(reading == null ? Categories.Title(key) : reading.Title,
                        bodyFont, brush, 34f, rowY + rowHeight / 2f - 10f);
                }

                float cx = 20f + colWidth * widths[0];
                string[] values;
                if (reading == null || !reading.Value.HasValue)
                {
                    values = new string[] { "—", "—", "—", "—", "未就绪" };
                }
                else
                {
                    values = new string[]
                    {
                        Theme.TemperatureText(reading.Value),
                        Theme.TemperatureText(reading.Min),
                        reading.Average.ToString("0.0") + "°",
                        Theme.TemperatureText(reading.Max),
                        Theme.TemperatureStatus(reading.Value)
                    };
                }

                for (int i = 0; i < values.Length; i++)
                {
                    float w = colWidth * widths[i + 1];
                    Color textColor = i == 0 ? Theme.TemperatureColor(reading == null ? null : reading.Value) :
                        (i == 4 ? Theme.TemperatureColor(reading == null ? null : reading.Value) : Theme.TextSecondary);
                    using (SolidBrush brush = new SolidBrush(textColor))
                    {
                        g.DrawString(values[i], i == 0 ? numberFont : bodyFont, brush,
                            new RectangleF(cx, rowY, w, rowHeight), AlignRight());
                    }
                    cx += w;
                }
                rowY += rowHeight;
            }
        }

        private static StringFormat AlignRight()
        {
            return Theme.Right;
        }

        private static StringFormat AlignLeft()
        {
            return Theme.Left;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                titleFont.Dispose();
                headerFont.Dispose();
                bodyFont.Dispose();
                numberFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class ToggleSwitch : Control
    {
        private bool checkedState;
        private readonly Font labelFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);

        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            Width = 46;
            Height = 26;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        public bool Checked
        {
            get { return checkedState; }
            set { checkedState = value; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            checkedState = !checkedState;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color fill = checkedState ? Theme.AccentDeep : Color.FromArgb(42, 55, 75);
            Theme.FillRounded(g, track, Height / 2f, fill);
            float knob = Height - 8f;
            float knobX = checkedState ? Width - knob - 4f : 4f;
            using (SolidBrush brush = new SolidBrush(Color.White))
            {
                g.FillEllipse(brush, knobX, 4f, knob, knob);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) labelFont.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class SegmentedControl : Control
    {
        private string[] items = new string[0];
        private int selectedIndex;
        private int hoverIndex = -1;
        private readonly Font font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);

        public event EventHandler SelectedIndexChanged;

        public SegmentedControl()
        {
            Height = 34;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public string[] Items
        {
            get { return items; }
            set { items = value; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return selectedIndex; }
            set
            {
                if (value < 0) value = 0;
                if (items.Length > 0 && value >= items.Length) value = items.Length - 1;
                selectedIndex = value;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = IndexAt(e.X);
            if (index != hoverIndex)
            {
                hoverIndex = index;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int index = IndexAt(e.X);
            if (index >= 0 && index != selectedIndex)
            {
                selectedIndex = index;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
            base.OnMouseClick(e);
        }

        private int IndexAt(int x)
        {
            if (items.Length == 0) return -1;
            float itemWidth = (float)Width / items.Length;
            int index = (int)(x / itemWidth);
            if (index < 0) index = 0;
            if (index >= items.Length) index = items.Length - 1;
            return index;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            RectangleF track = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRounded(g, track, 8f, Color.FromArgb(18, 26, 41));
            if (items.Length == 0) return;
            float itemWidth = (float)Width / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF item = new RectangleF(i * itemWidth + 3f, 3f, itemWidth - 6f, Height - 6f);
                if (i == selectedIndex)
                {
                    Theme.FillRounded(g, item, 6f, Color.FromArgb(42, 63, 92));
                }
                else if (i == hoverIndex)
                {
                    Theme.FillRounded(g, item, 6f, Color.FromArgb(26, 38, 56));
                }
                Color text = i == selectedIndex ? Theme.TextPrimary : Theme.TextMuted;
                using (SolidBrush brush = new SolidBrush(text))
                {
                    g.DrawString(items[i], font, brush, item, Centered());
                }
            }
        }

        private static StringFormat Centered()
        {
            return Theme.Center;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) font.Dispose();
            base.Dispose(disposing);
        }
    }
}
