using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace MainPage.Controls
{
    public class SpiderChartControl : FrameworkElement
    {
        public double[] OptimalValues
        {
            get { return (double[])GetValue(OptimalValuesProperty); }
            set { SetValue(OptimalValuesProperty, value); }
        }

        public static readonly DependencyProperty OptimalValuesProperty =
            DependencyProperty.Register(nameof(OptimalValues), typeof(double[]),
                typeof(SpiderChartControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public double[] CurrentValues
        {
            get { return (double[])GetValue(CurrentValuesProperty); }
            set { SetValue(CurrentValuesProperty, value); }
        }

        public static readonly DependencyProperty CurrentValuesProperty =
            DependencyProperty.Register(nameof(CurrentValues), typeof(double[]),
                typeof(SpiderChartControl),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            if (OptimalValues == null || CurrentValues == null) return;

            int count = OptimalValues.Length;
            double radius = Math.Min(ActualWidth, ActualHeight) / 2 - 40;
            Point center = new Point(ActualWidth / 2, ActualHeight / 2);

            string[] labels = { "位置精度", "角度精度", "成本" };

            // === 归一化 ===
            double[] max = new double[count];
            for (int i = 0; i < count; i++)
            {
                max[i] = Math.Max(OptimalValues[i], CurrentValues[i]);
                if (max[i] == 0) max[i] = 1;
            }

            // === 画刻度圈 ===
            for (int level = 1; level <= 5; level++)
            {
                double r = radius * level / 5;
                DrawCircle(dc, center, r);
            }

            // === 画轴 + 标签 ===
            for (int i = 0; i < count; i++)
            {
                double angle = 2 * Math.PI * i / count - Math.PI / 2;

                Point end = new Point(
                    center.X + radius * Math.Cos(angle),
                    center.Y + radius * Math.Sin(angle));

                dc.DrawLine(new Pen(Brushes.Gray, 1), center, end);

                // 标签
                var text = new FormattedText(
                    labels.Length > i ? labels[i] : $"F{i + 1}",
                    System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    12,
                    Brushes.Black,
                    1.25);

                dc.DrawText(text, new Point(end.X - 20, end.Y - 10));
            }

            DrawData(dc, center, radius, OptimalValues, max, Brushes.Blue);
            DrawData(dc, center, radius, CurrentValues, max, Brushes.Red);
            DrawLegend(dc);
        }

        private void DrawData(DrawingContext dc, Point center, double radius,
            double[] values, double[] maxValues, Brush brush, double thickness = 2)
        {
            int count = values.Length;
            Point[] points = new Point[count];

            for (int i = 0; i < count; i++)
            {
                double normalized = values[i] / maxValues[i];

                double angle = 2 * Math.PI * i / count - Math.PI / 2;

                points[i] = new Point(
                    center.X + radius * normalized * Math.Cos(angle),
                    center.Y + radius * normalized * Math.Sin(angle));
            }

            // 填充
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(points[0], true, true);
                ctx.PolyLineTo(points.Skip(1).ToArray(), true, true);
            }

            dc.DrawGeometry(
                new SolidColorBrush(Color.FromArgb(60,
                    ((SolidColorBrush)brush).Color.R,
                    ((SolidColorBrush)brush).Color.G,
                    ((SolidColorBrush)brush).Color.B)),
                new Pen(brush, thickness),
                geo);
        }

        private void DrawPolygon(DrawingContext dc, Point center, double radius,
            int count, Brush fill, Pen pen)
        {
            Point[] points = new Point[count];

            for (int i = 0; i < count; i++)
            {
                double angle = 2 * Math.PI * i / count - Math.PI / 2;

                points[i] = new Point(
                    center.X + radius * Math.Cos(angle),
                    center.Y + radius * Math.Sin(angle));
            }

            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(points[0], true, true);
                ctx.PolyLineTo(points.Skip(1).ToArray(), true, true);
            }

            dc.DrawGeometry(fill, pen, geo);
        }

        private void DrawCircle(DrawingContext dc, Point center, double r)
        {
            dc.DrawEllipse(null, new Pen(Brushes.LightGray, 0.5), center, r, r);
        }

        private void DrawLegend(DrawingContext dc)
        {
            double startX = ActualWidth - 110;
            double startY = 10;

            double boxSize = 12;
            double gap = 6;

            Typeface typeface = new Typeface("Segoe UI");

            // 🔵 最优方案
            dc.DrawRectangle(Brushes.Blue, null,
                new Rect(startX, startY, boxSize, boxSize));

            var text1 = new FormattedText(
                "最优方案",
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                12,
                Brushes.Black,
                1.25);

            dc.DrawText(text1, new Point(startX + boxSize + gap, startY - 2));

            // 🔴 当前方案
            double y2 = startY + 20;

            dc.DrawRectangle(Brushes.Red, null,
                new Rect(startX, y2, boxSize, boxSize));

            var text2 = new FormattedText(
                "当前方案",
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                12,
                Brushes.Black,
                1.25);

            dc.DrawText(text2, new Point(startX + boxSize + gap, y2 - 2));
        }
    }
}