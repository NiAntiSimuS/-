using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GraphicEditor
{
    public class LineShape : ShapeBase
    {
        public LineShape()
        {
            Shape = new Line();
            StrokeColor = Brushes.Black;
            FillColor = Brushes.Transparent;
            StrokeThickness = 2;
            HasFill = false;
        }

        public override void UpdateShape()
        {
            var line = (Line)Shape;
            line.X1 = StartPoint.X;
            line.Y1 = StartPoint.Y;
            line.X2 = EndPoint.X;
            line.Y2 = EndPoint.Y;
            line.Stroke = StrokeColor;
            line.StrokeThickness = StrokeThickness;
        }

        public override bool ContainsPoint(Point point)
        {
            var line = (Line)Shape;
            // Упрощенная проверка попадания в линию
            double distance = PointToLineDistance(point, new Point(line.X1, line.Y1), new Point(line.X2, line.Y2));
            return distance < 5; // 5 пикселей - радиус попадания
        }

        private double PointToLineDistance(Point point, Point lineStart, Point lineEnd)
        {
            double A = point.X - lineStart.X;
            double B = point.Y - lineStart.Y;
            double C = lineEnd.X - lineStart.X;
            double D = lineEnd.Y - lineStart.Y;

            double dot = A * C + B * D;
            double len_sq = C * C + D * D;
            double param = (len_sq != 0) ? dot / len_sq : -1;

            double xx, yy;

            if (param < 0)
            {
                xx = lineStart.X;
                yy = lineStart.Y;
            }
            else if (param > 1)
            {
                xx = lineEnd.X;
                yy = lineEnd.Y;
            }
            else
            {
                xx = lineStart.X + param * C;
                yy = lineStart.Y + param * D;
            }

            double dx = point.X - xx;
            double dy = point.Y - yy;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}