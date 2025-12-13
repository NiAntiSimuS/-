using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GraphicEditor
{
    public class EllipseShape : ShapeBase
    {
        public EllipseShape()
        {
            Shape = new Ellipse();
            StrokeColor = Brushes.Black;
            FillColor = Brushes.Transparent;
            StrokeThickness = 2;
            HasFill = false;
        }

        public override void UpdateShape()
        {
            var ellipse = (Ellipse)Shape;
            ellipse.Stroke = StrokeColor;
            ellipse.Fill = HasFill ? FillColor : Brushes.Transparent;
            ellipse.StrokeThickness = StrokeThickness;

            Canvas.SetLeft(ellipse, Math.Min(StartPoint.X, EndPoint.X));
            Canvas.SetTop(ellipse, Math.Min(StartPoint.Y, EndPoint.Y));
            ellipse.Width = Math.Abs(EndPoint.X - StartPoint.X);
            ellipse.Height = Math.Abs(EndPoint.Y - StartPoint.Y);
        }

        public override bool ContainsPoint(Point point)
        {
            var ellipse = (Ellipse)Shape;
            var left = Canvas.GetLeft(ellipse);
            var top = Canvas.GetTop(ellipse);
            var width = ellipse.Width;
            var height = ellipse.Height;

            // Проверка попадания в эллипс
            double centerX = left + width / 2;
            double centerY = top + height / 2;
            double radiusX = width / 2;
            double radiusY = height / 2;

            double normalizedX = (point.X - centerX) / radiusX;
            double normalizedY = (point.Y - centerY) / radiusY;

            return (normalizedX * normalizedX + normalizedY * normalizedY) <= 1.0;
        }
    }
}