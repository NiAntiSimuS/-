using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GraphicEditor
{
    public class RectangleShape : ShapeBase
    {
        public RectangleShape()
        {
            Shape = new Rectangle();
            StrokeColor = Brushes.Black;
            FillColor = Brushes.Transparent;
            StrokeThickness = 2;
            HasFill = false;
        }

        public override void UpdateShape()
        {
            var rect = (Rectangle)Shape;
            rect.Stroke = StrokeColor;
            rect.Fill = HasFill ? FillColor : Brushes.Transparent;
            rect.StrokeThickness = StrokeThickness;

            Canvas.SetLeft(rect, Math.Min(StartPoint.X, EndPoint.X));
            Canvas.SetTop(rect, Math.Min(StartPoint.Y, EndPoint.Y));
            rect.Width = Math.Abs(EndPoint.X - StartPoint.X);
            rect.Height = Math.Abs(EndPoint.Y - StartPoint.Y);
        }

        public override bool ContainsPoint(Point point)
        {
            var rect = (Rectangle)Shape;
            var left = Canvas.GetLeft(rect);
            var top = Canvas.GetTop(rect);

            return point.X >= left && point.X <= left + rect.Width &&
                   point.Y >= top && point.Y <= top + rect.Height;
        }
    }
}