using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GraphicEditor
{
    public abstract class ShapeBase
    {
        public Shape Shape { get; protected set; }
        public Point StartPoint { get; set; }
        public Point EndPoint { get; set; }
        public Brush StrokeColor { get; set; }
        public Brush FillColor { get; set; }
        public double StrokeThickness { get; set; }
        public bool HasFill { get; set; }

        public abstract void UpdateShape();
        public abstract bool ContainsPoint(Point point);
    }
}