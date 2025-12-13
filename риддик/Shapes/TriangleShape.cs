using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GraphicEditor
{
    public class TriangleShape : ShapeBase
    {
        public TriangleShape()
        {
            Shape = new Polygon();
            StrokeColor = Brushes.Black;
            FillColor = Brushes.Transparent;
            StrokeThickness = 2;
            HasFill = false;
        }

        public override void UpdateShape()
        {
            var triangle = (Polygon)Shape;
            triangle.Stroke = StrokeColor;
            triangle.Fill = HasFill ? FillColor : Brushes.Transparent;
            triangle.StrokeThickness = StrokeThickness;

            triangle.Points.Clear();
            triangle.Points.Add(new Point(StartPoint.X, EndPoint.Y));
            triangle.Points.Add(new Point(EndPoint.X, EndPoint.Y));
            triangle.Points.Add(new Point((StartPoint.X + EndPoint.X) / 2, StartPoint.Y));
        }

        public override bool ContainsPoint(Point point)
        {
            var triangle = (Polygon)Shape;
            if (triangle.Points.Count < 3) return false;

            // Используем алгоритм winding number для проверки попадания в полигон
            return IsPointInPolygon(triangle.Points, point);
        }

        private bool IsPointInPolygon(PointCollection polygon, Point point)
        {
            int windingNumber = 0;

            for (int i = 0; i < polygon.Count; i++)
            {
                Point current = polygon[i];
                Point next = polygon[(i + 1) % polygon.Count];

                if (current.Y <= point.Y)
                {
                    if (next.Y > point.Y && IsLeft(current, next, point) > 0)
                        windingNumber++;
                }
                else
                {
                    if (next.Y <= point.Y && IsLeft(current, next, point) < 0)
                        windingNumber--;
                }
            }

            return windingNumber != 0;
        }

        private double IsLeft(Point a, Point b, Point c)
        {
            return (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
        }
    }
}