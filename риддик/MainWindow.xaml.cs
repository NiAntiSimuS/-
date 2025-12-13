using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;
using System.Windows.Media.Imaging;
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace GraphicEditor
{
    public partial class MainWindow : Window
    {
        private ToolType currentTool = ToolType.Select;
        private Point startPoint;
        private Point endPoint;
        private Shape currentShape;
        private bool isDrawing = false;
        private bool isMoving = false;
        private bool isErasing = false;
        private Point moveStartPoint;
        private Shape selectedShape;
        private Brush currentStrokeColor = Brushes.Black;
        private Brush currentFillColor = Brushes.Transparent;
        private double currentStrokeThickness = 2;
        private bool hasFill = false;

        // История действий
        private Stack<CanvasState> undoStack = new Stack<CanvasState>();
        private Stack<CanvasState> redoStack = new Stack<CanvasState>();

        // Коллекция для хранения фигур
        private ObservableCollection<Shape> shapes = new ObservableCollection<Shape>();

        public MainWindow()
        {
            InitializeComponent();
            InitializeColorComboBoxes();
            UpdateStatus("Готов к работе");
            UpdateCurrentColorDisplays();

            // Подписываемся на изменения коллекции фигур
            shapes.CollectionChanged += Shapes_CollectionChanged;

            // Сохраняем начальное состояние
            SaveState();
        }

        private void InitializeColorComboBoxes()
        {
            var colors = new[] { "Black", "Red", "Green", "Blue", "Yellow", "Purple", "Orange", "Gray", "Brown", "Pink", "White" };
            foreach (var color in colors)
            {
                StrokeColorCombo.Items.Add(color);
                FillColorCombo.Items.Add(color);
            }
            StrokeColorCombo.SelectedIndex = 0;
            FillColorCombo.SelectedIndex = 1;
        }

        private void UpdateCurrentColorDisplays()
        {
            if (CurrentStrokeColor != null)
                CurrentStrokeColor.Fill = currentStrokeColor;

            if (CurrentFillColor != null)
                CurrentFillColor.Fill = hasFill ? currentFillColor : Brushes.Transparent;
        }

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            startPoint = e.GetPosition(DrawingCanvas);

            switch (currentTool)
            {
                case ToolType.Select:
                    if (SelectShape(startPoint))
                    {
                        isMoving = true;
                        moveStartPoint = startPoint;
                    }
                    break;
                case ToolType.Line:
                case ToolType.Rectangle:
                case ToolType.Ellipse:
                case ToolType.Triangle:
                    StartDrawing();
                    break;
                case ToolType.Text:
                    AddText(startPoint);
                    break;
                case ToolType.Fill:
                    FillShape(startPoint);
                    break;
                case ToolType.Eraser:
                    isErasing = true;
                    EraseAtPoint(startPoint);
                    break;
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            var currentPoint = e.GetPosition(DrawingCanvas);
            UpdateStatus($"X: {currentPoint.X:F0}, Y: {currentPoint.Y:F0}");

            if (isDrawing && currentShape != null)
            {
                endPoint = currentPoint;
                UpdateCurrentShape();
            }
            else if (isMoving && selectedShape != null)
            {
                // Перемещение выбранной фигуры
                double deltaX = currentPoint.X - moveStartPoint.X;
                double deltaY = currentPoint.Y - moveStartPoint.Y;

                if (selectedShape is Line line)
                {
                    line.X1 += deltaX;
                    line.Y1 += deltaY;
                    line.X2 += deltaX;
                    line.Y2 += deltaY;
                }
                else if (selectedShape is Rectangle || selectedShape is Ellipse)
                {
                    double left = Canvas.GetLeft(selectedShape);
                    double top = Canvas.GetTop(selectedShape);
                    Canvas.SetLeft(selectedShape, left + deltaX);
                    Canvas.SetTop(selectedShape, top + deltaY);
                }
                else if (selectedShape is Polygon polygon)
                {
                    for (int i = 0; i < polygon.Points.Count; i++)
                    {
                        polygon.Points[i] = new Point(
                            polygon.Points[i].X + deltaX,
                            polygon.Points[i].Y + deltaY);
                    }
                }

                moveStartPoint = currentPoint;
            }
            else if (isErasing)
            {
                EraseAtPoint(currentPoint);
            }
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (isDrawing)
            {
                isDrawing = false;
                if (currentShape != null)
                {
                    shapes.Add(currentShape);
                    currentShape = null;
                    SaveState();
                }
            }
            isMoving = false;
            isErasing = false;
        }

        // ДОБАВЛЕННЫЙ МЕТОД - обработка выхода мыши за пределы канваса
        private void Canvas_MouseLeave(object sender, MouseEventArgs e)
        {
            if (isDrawing)
            {
                isDrawing = false;
                if (currentShape != null)
                {
                    shapes.Add(currentShape);
                    currentShape = null;
                    SaveState();
                }
            }
            isMoving = false;
            isErasing = false;
        }

        private void StartDrawing()
        {
            isDrawing = true;
            currentShape = CreateShape();
            if (currentShape != null)
            {
                DrawingCanvas.Children.Add(currentShape);
            }
        }

        private Shape CreateShape()
        {
            switch (currentTool)
            {
                case ToolType.Line:
                    return new Line
                    {
                        Stroke = currentStrokeColor,
                        StrokeThickness = currentStrokeThickness,
                        X1 = startPoint.X,
                        Y1 = startPoint.Y,
                        X2 = startPoint.X,
                        Y2 = startPoint.Y
                    };
                case ToolType.Rectangle:
                    var rect = new Rectangle
                    {
                        Stroke = currentStrokeColor,
                        Fill = hasFill ? currentFillColor : Brushes.Transparent,
                        StrokeThickness = currentStrokeThickness
                    };
                    Canvas.SetLeft(rect, startPoint.X);
                    Canvas.SetTop(rect, startPoint.Y);
                    return rect;
                case ToolType.Ellipse:
                    var ellipse = new Ellipse
                    {
                        Stroke = currentStrokeColor,
                        Fill = hasFill ? currentFillColor : Brushes.Transparent,
                        StrokeThickness = currentStrokeThickness
                    };
                    Canvas.SetLeft(ellipse, startPoint.X);
                    Canvas.SetTop(ellipse, startPoint.Y);
                    return ellipse;
                case ToolType.Triangle:
                    return new Polygon
                    {
                        Stroke = currentStrokeColor,
                        Fill = hasFill ? currentFillColor : Brushes.Transparent,
                        StrokeThickness = currentStrokeThickness,
                        Points = new PointCollection()
                    };
                default:
                    return null;
            }
        }

        private void UpdateCurrentShape()
        {
            if (currentShape == null) return;

            switch (currentTool)
            {
                case ToolType.Line:
                    var line = (Line)currentShape;
                    line.X2 = endPoint.X;
                    line.Y2 = endPoint.Y;
                    break;
                case ToolType.Rectangle:
                    var rect = (Rectangle)currentShape;
                    Canvas.SetLeft(rect, Math.Min(startPoint.X, endPoint.X));
                    Canvas.SetTop(rect, Math.Min(startPoint.Y, endPoint.Y));
                    rect.Width = Math.Abs(endPoint.X - startPoint.X);
                    rect.Height = Math.Abs(endPoint.Y - startPoint.Y);
                    break;
                case ToolType.Ellipse:
                    var ellipse = (Ellipse)currentShape;
                    Canvas.SetLeft(ellipse, Math.Min(startPoint.X, endPoint.X));
                    Canvas.SetTop(ellipse, Math.Min(startPoint.Y, endPoint.Y));
                    ellipse.Width = Math.Abs(endPoint.X - startPoint.X);
                    ellipse.Height = Math.Abs(endPoint.Y - startPoint.Y);
                    break;
                case ToolType.Triangle:
                    var triangle = (Polygon)currentShape;
                    triangle.Points.Clear();
                    triangle.Points.Add(new Point(startPoint.X, endPoint.Y));
                    triangle.Points.Add(new Point(endPoint.X, endPoint.Y));
                    triangle.Points.Add(new Point((startPoint.X + endPoint.X) / 2, startPoint.Y));
                    break;
            }
        }

        private bool SelectShape(Point point)
        {
            // Clear previous selection
            if (selectedShape != null)
            {
                selectedShape.Stroke = GetOriginalStrokeColor(selectedShape);
                selectedShape = null;
            }

            // Find shape at point (проверяем с конца для выбора верхних фигур)
            for (int i = shapes.Count - 1; i >= 0; i--)
            {
                var shape = shapes[i];
                if (IsPointInShape(shape, point))
                {
                    selectedShape = shape;
                    selectedShape.Stroke = Brushes.Red;
                    UpdateStatus("Фигура выбрана");
                    return true;
                }
            }
            return false;
        }

        private Brush GetOriginalStrokeColor(Shape shape)
        {
            // Возвращаем оригинальный цвет обводки
            return currentStrokeColor;
        }

        private bool IsPointInShape(Shape shape, Point point)
        {
            if (shape is Line line)
            {
                double distance = PointToLineDistance(point, new Point(line.X1, line.Y1), new Point(line.X2, line.Y2));
                return distance < 5;
            }
            else if (shape is Rectangle rect)
            {
                var left = Canvas.GetLeft(rect);
                var top = Canvas.GetTop(rect);
                return point.X >= left && point.X <= left + rect.Width &&
                       point.Y >= top && point.Y <= top + rect.Height;
            }
            else if (shape is Ellipse ellipse)
            {
                var left = Canvas.GetLeft(ellipse);
                var top = Canvas.GetTop(ellipse);
                var width = ellipse.Width;
                var height = ellipse.Height;

                double centerX = left + width / 2;
                double centerY = top + height / 2;
                double radiusX = width / 2;
                double radiusY = height / 2;

                double normalizedX = (point.X - centerX) / radiusX;
                double normalizedY = (point.Y - centerY) / radiusY;

                return (normalizedX * normalizedX + normalizedY * normalizedY) <= 1.0;
            }
            else if (shape is Polygon polygon)
            {
                return IsPointInPolygon(polygon.Points, point);
            }

            return false;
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

        private bool IsPointInPolygon(PointCollection polygon, Point point)
        {
            if (polygon == null || polygon.Count < 3) return false;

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

        private void FillShape(Point point)
        {
            for (int i = shapes.Count - 1; i >= 0; i--)
            {
                var shape = shapes[i];
                if (IsPointInShape(shape, point))
                {
                    if (shape is Rectangle rect)
                    {
                        rect.Fill = currentFillColor;
                    }
                    else if (shape is Ellipse ellipse)
                    {
                        ellipse.Fill = currentFillColor;
                    }
                    else if (shape is Polygon polygon)
                    {
                        polygon.Fill = currentFillColor;
                    }
                    UpdateStatus("Фигура залита");
                    SaveState();
                    break;
                }
            }
        }

        private void EraseAtPoint(Point point)
        {
            // Область ластика (круг радиусом 10 пикселей)
            double eraseRadius = 10;

            // Создаем временный контейнер для удаляемых фигур
            List<Shape> shapesToRemove = new List<Shape>();

            foreach (var shape in shapes)
            {
                if (IsPointInEraseArea(shape, point, eraseRadius))
                {
                    shapesToRemove.Add(shape);
                }
            }

            // Удаляем найденные фигуры
            foreach (var shape in shapesToRemove)
            {
                DrawingCanvas.Children.Remove(shape);
                shapes.Remove(shape);
            }

            if (shapesToRemove.Count > 0)
            {
                SaveState();
            }
        }

        private bool IsPointInEraseArea(Shape shape, Point eraseCenter, double radius)
        {
            // Проверяем попадание в область ластика для разных типов фигур
            if (shape is Line line)
            {
                // Для линии проверяем расстояние до отрезка
                return PointToLineDistance(eraseCenter, new Point(line.X1, line.Y1), new Point(line.X2, line.Y2)) <= radius;
            }
            else if (shape is Rectangle rect)
            {
                var left = Canvas.GetLeft(rect);
                var top = Canvas.GetTop(rect);
                var right = left + rect.Width;
                var bottom = top + rect.Height;

                // Проверяем пересечение области ластика с прямоугольником
                return eraseCenter.X + radius >= left && eraseCenter.X - radius <= right &&
                       eraseCenter.Y + radius >= top && eraseCenter.Y - radius <= bottom;
            }
            else if (shape is Ellipse ellipse)
            {
                var left = Canvas.GetLeft(ellipse);
                var top = Canvas.GetTop(ellipse);
                double centerX = left + ellipse.Width / 2;
                double centerY = top + ellipse.Height / 2;

                // Проверяем расстояние до центра эллипса
                double distance = Math.Sqrt(Math.Pow(eraseCenter.X - centerX, 2) + Math.Pow(eraseCenter.Y - centerY, 2));
                return distance <= radius + Math.Max(ellipse.Width, ellipse.Height) / 2;
            }
            else if (shape is Polygon polygon)
            {
                // Для полигона проверяем попадание в любую из точек или близость к сторонам
                foreach (var pt in polygon.Points)
                {
                    if (Math.Sqrt(Math.Pow(eraseCenter.X - pt.X, 2) + Math.Pow(eraseCenter.Y - pt.Y, 2)) <= radius)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void AddText(Point position)
        {
            var textBox = new TextBox
            {
                Width = 100,
                Height = 25,
                FontSize = 12,
                Background = Brushes.White,
                Foreground = currentStrokeColor,
                BorderBrush = Brushes.Gray,
                BorderThickness = new Thickness(1)
            };

            textBox.LostFocus += (s, e) =>
            {
                if (s is TextBox tb && !string.IsNullOrEmpty(tb.Text))
                {
                    var textBlock = new TextBlock
                    {
                        Text = tb.Text,
                        Foreground = tb.Foreground,
                        FontSize = tb.FontSize,
                        Background = Brushes.Transparent
                    };

                    Canvas.SetLeft(textBlock, Canvas.GetLeft(tb));
                    Canvas.SetTop(textBlock, Canvas.GetTop(tb));
                    DrawingCanvas.Children.Add(textBlock);
                    DrawingCanvas.Children.Remove(tb);

                    // Сохраняем как прямоугольник для совместимости
                    var textRect = new Rectangle
                    {
                        Width = textBlock.ActualWidth,
                        Height = textBlock.ActualHeight,
                        Stroke = Brushes.Transparent,
                        Fill = Brushes.Transparent
                    };
                    Canvas.SetLeft(textRect, Canvas.GetLeft(textBlock));
                    Canvas.SetTop(textRect, Canvas.GetTop(textBlock));
                    shapes.Add(textRect);
                    SaveState();
                }
            };

            textBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    var tb = s as TextBox;
                    tb?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                }
            };

            Canvas.SetLeft(textBox, position.X);
            Canvas.SetTop(textBox, position.Y);
            DrawingCanvas.Children.Add(textBox);
            textBox.Focus();
            UpdateStatus("Введите текст");
        }

        // История действий
        private void Shapes_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Автоматическое сохранение состояния при изменении коллекции
            // SaveState(); // Раскомментируйте если нужно сохранять состояние при каждом изменении
        }

        private void SaveState()
        {
            var state = new CanvasState(shapes);
            undoStack.Push(state);
            redoStack.Clear();
        }

        private void Undo()
        {
            if (undoStack.Count > 1)
            {
                redoStack.Push(undoStack.Pop());
                var previousState = undoStack.Peek();
                RestoreState(previousState);
                UpdateStatus("Действие отменено");
            }
            else
            {
                UpdateStatus("Нечего отменять");
            }
        }

        private void Redo()
        {
            if (redoStack.Count > 0)
            {
                var state = redoStack.Pop();
                undoStack.Push(state);
                RestoreState(state);
                UpdateStatus("Действие возвращено");
            }
            else
            {
                UpdateStatus("Нечего возвращать");
            }
        }

        private void RestoreState(CanvasState state)
        {
            DrawingCanvas.Children.Clear();
            shapes.Clear();

            foreach (var shape in state.Shapes)
            {
                DrawingCanvas.Children.Add(shape);
                shapes.Add(shape);
            }

            selectedShape = null;
        }

        private void UpdateStatus(string message)
        {
            StatusText.Text = message;
        }

        // Обработка клавиш для Delete, Undo, Redo
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key == Key.Delete && selectedShape != null)
            {
                DeleteSelectedShape();
            }
            else if (e.Key == Key.Z && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                Undo();
            }
            else if (e.Key == Key.Y && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                Redo();
            }
        }

        private void DeleteSelectedShape()
        {
            if (selectedShape != null)
            {
                DrawingCanvas.Children.Remove(selectedShape);
                shapes.Remove(selectedShape);
                selectedShape = null;
                SaveState();
                UpdateStatus("Объект удален");
            }
        }

        // Tool event handlers
        private void SelectTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Select;
        private void LineTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Line;
        private void RectangleTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Rectangle;
        private void EllipseTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Ellipse;
        private void TriangleTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Triangle;
        private void TextTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Text;
        private void FillTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Fill;
        private void CurveTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Curve;
        private void EraserTool_Checked(object sender, RoutedEventArgs e) => currentTool = ToolType.Eraser;

        // Menu event handlers
        private void NewProject_Click(object sender, RoutedEventArgs e)
        {
            DrawingCanvas.Children.Clear();
            shapes.Clear();
            selectedShape = null;
            undoStack.Clear();
            redoStack.Clear();
            SaveState();
            UpdateStatus("Новый проект создан");
        }

        private void OpenProject_Click(object sender, RoutedEventArgs e)
        {
            var openDialog = new OpenFileDialog
            {
                Filter = "Graphic Editor Files (*.gef)|*.gef|All files (*.*)|*.*"
            };

            if (openDialog.ShowDialog() == true)
            {
                // TODO: Implement loading logic
                UpdateStatus("Проект загружен");
            }
        }

        private void SaveProject_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "Graphic Editor Files (*.gef)|*.gef|All files (*.*)|*.*"
            };

            if (saveDialog.ShowDialog() == true)
            {
                // TODO: Implement saving logic
                UpdateStatus("Проект сохранен");
            }
        }

        private void ExportToPng_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "PNG Files (*.png)|*.png"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var renderBitmap = new RenderTargetBitmap(
                        (int)DrawingCanvas.ActualWidth,
                        (int)DrawingCanvas.ActualHeight,
                        96d, 96d, PixelFormats.Pbgra32);

                    renderBitmap.Render(DrawingCanvas);

                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                    using (var fileStream = new FileStream(saveDialog.FileName, FileMode.Create))
                    {
                        encoder.Save(fileStream);
                    }

                    UpdateStatus("Экспорт в PNG завершен");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportToJpeg_Click(object sender, RoutedEventArgs e)
        {
            var saveDialog = new SaveFileDialog
            {
                Filter = "JPEG Files (*.jpg)|*.jpg"
            };

            if (saveDialog.ShowDialog() == true)
            {
                try
                {
                    var renderBitmap = new RenderTargetBitmap(
                        (int)DrawingCanvas.ActualWidth,
                        (int)DrawingCanvas.ActualHeight,
                        96d, 96d, PixelFormats.Pbgra32);

                    renderBitmap.Render(DrawingCanvas);

                    var encoder = new JpegBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                    using (var fileStream = new FileStream(saveDialog.FileName, FileMode.Create))
                    {
                        encoder.Save(fileStream);
                    }

                    UpdateStatus("Экспорт в JPEG завершен");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e) => Close();

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            DeleteSelectedShape();
        }

        private void BringToFront_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape != null)
            {
                var index = DrawingCanvas.Children.IndexOf(selectedShape);
                if (index < DrawingCanvas.Children.Count - 1)
                {
                    DrawingCanvas.Children.Remove(selectedShape);
                    DrawingCanvas.Children.Add(selectedShape);
                    UpdateStatus("Объект перемещен на передний план");
                    SaveState();
                }
            }
        }

        private void SendToBack_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape != null)
            {
                var index = DrawingCanvas.Children.IndexOf(selectedShape);
                if (index > 0)
                {
                    DrawingCanvas.Children.Remove(selectedShape);
                    DrawingCanvas.Children.Insert(0, selectedShape);
                    UpdateStatus("Объект перемещен на задний план");
                    SaveState();
                }
            }
        }

        private void Color_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Rectangle rect)
            {
                currentStrokeColor = rect.Fill;
                UpdateCurrentColorDisplays();
                UpdateStatus("Цвет обводки изменен");
            }
        }

        private void CustomColor_Click(object sender, RoutedEventArgs e)
        {
            var color = Colors.LightBlue;
            currentStrokeColor = new SolidColorBrush(color);
            UpdateCurrentColorDisplays();
            UpdateStatus("Выбран пользовательский цвет");
        }

        private void StrokeColor_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (StrokeColorCombo.SelectedItem != null)
            {
                var colorName = StrokeColorCombo.SelectedItem.ToString();
                currentStrokeColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorName));
                UpdateCurrentColorDisplays();
            }
        }

        private void FillColor_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (FillColorCombo.SelectedItem != null)
            {
                var colorName = FillColorCombo.SelectedItem.ToString();
                currentFillColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorName));
                UpdateCurrentColorDisplays();
            }
        }

        private void StrokeThickness_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            currentStrokeThickness = e.NewValue;
        }

        private void Fill_Changed(object sender, RoutedEventArgs e)
        {
            hasFill = FillCheckBox.IsChecked ?? false;
            UpdateCurrentColorDisplays();
        }

        // Tool button click handlers
        private void SelectTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Select;
        private void LineTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Line;
        private void RectangleTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Rectangle;
        private void EllipseTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Ellipse;
        private void TriangleTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Triangle;
        private void TextTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Text;
        private void FillTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Fill;
        private void CurveTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Curve;
        private void EraserTool_Click(object sender, RoutedEventArgs e) => currentTool = ToolType.Eraser;

        private void Rotate_Click(object sender, RoutedEventArgs e)
        {
            if (selectedShape != null)
            {
                // TODO: Implement rotation logic
                UpdateStatus("Вращение (в разработке)");
            }
        }

        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            Undo();
        }

        private void Redo_Click(object sender, RoutedEventArgs e)
        {
            Redo();
        }
    }

    public enum ToolType
    {
        Select,
        Line,
        Rectangle,
        Ellipse,
        Triangle,
        Text,
        Fill,
        Curve,
        Eraser
    }

    // Класс для хранения состояния канваса
    public class CanvasState
    {
        public List<Shape> Shapes { get; }

        public CanvasState(IEnumerable<Shape> shapes)
        {
            Shapes = new List<Shape>();
            foreach (var shape in shapes)
            {
                // Создаем копии фигур для сохранения состояния
                Shapes.Add(CloneShape(shape));
            }
        }

        private Shape CloneShape(Shape original)
        {
            if (original is Line originalLine)
            {
                return new Line
                {
                    X1 = originalLine.X1,
                    Y1 = originalLine.Y1,
                    X2 = originalLine.X2,
                    Y2 = originalLine.Y2,
                    Stroke = originalLine.Stroke,
                    StrokeThickness = originalLine.StrokeThickness
                };
            }
            else if (original is Rectangle originalRect)
            {
                var rect = new Rectangle
                {
                    Width = originalRect.Width,
                    Height = originalRect.Height,
                    Stroke = originalRect.Stroke,
                    Fill = originalRect.Fill,
                    StrokeThickness = originalRect.StrokeThickness
                };
                Canvas.SetLeft(rect, Canvas.GetLeft(originalRect));
                Canvas.SetTop(rect, Canvas.GetTop(originalRect));
                return rect;
            }
            else if (original is Ellipse originalEllipse)
            {
                var ellipse = new Ellipse
                {
                    Width = originalEllipse.Width,
                    Height = originalEllipse.Height,
                    Stroke = originalEllipse.Stroke,
                    Fill = originalEllipse.Fill,
                    StrokeThickness = originalEllipse.StrokeThickness
                };
                Canvas.SetLeft(ellipse, Canvas.GetLeft(originalEllipse));
                Canvas.SetTop(ellipse, Canvas.GetTop(originalEllipse));
                return ellipse;
            }
            else if (original is Polygon originalPolygon)
            {
                var polygon = new Polygon
                {
                    Stroke = originalPolygon.Stroke,
                    Fill = originalPolygon.Fill,
                    StrokeThickness = originalPolygon.StrokeThickness,
                    Points = new PointCollection(originalPolygon.Points)
                };
                return polygon;
            }

            return null;
        }
    }
}