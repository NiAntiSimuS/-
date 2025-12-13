using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GraphicEditor
{
    public class TextShape : ShapeBase
    {
        private TextBlock _textBlock;

        public TextShape(TextBlock textBlock)
        {
            _textBlock = textBlock;
            Shape = new Rectangle
            {
                Stroke = Brushes.Transparent,
                Fill = Brushes.Transparent
            }; // Заглушка для совместимости
            StrokeColor = Brushes.Black;
            FillColor = Brushes.Transparent;
        }

        public override void UpdateShape()
        {
            // Для текста обновление не требуется
        }

        public override bool ContainsPoint(Point point)
        {
            var left = Canvas.GetLeft(_textBlock);
            var top = Canvas.GetTop(_textBlock);

            return point.X >= left && point.X <= left + _text