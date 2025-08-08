using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Timer = System.Timers.Timer;

namespace DrawingBitMAP
{
    internal class MainWindowViewModel: INotifyPropertyChanged
    {
        private const int BitmapWidth = 900;
        private const int BitmapHeight = 300;

        private WriteableBitmap _bitmap;
        public WriteableBitmap Bitmap
        {
            get { return _bitmap; }
            set
            { 
                if (value == _bitmap) return;
                _bitmap = value;
                OnPropertyChanged(nameof(Bitmap));
            }
        }

        private int _fps = 30;
        public int Fps
        {
            get { return _fps; }
            set
            {
                if (_fps.CompareTo(value) == 0) return;
                _fps = value;
                OnPropertyChanged(nameof(Fps));
                if (_timer?.Enabled == true)
                    StartTimer();
            }
        }

        public ICommand StartCommand { get; }
        public ICommand StopCommand { get; }

        public ICommand ClearCommand { get; }

        private Timer _timer;
        private Random _random = new Random();
        private int _textY = 0;
        private int _textX = BitmapWidth/3*2;


        public MainWindowViewModel()
        {
            Bitmap = CreateBitmap(Colors.AliceBlue);

            StartCommand = new RelayCommand(StartTimer);
            StopCommand = new RelayCommand(StopTimer);
            ClearCommand = new RelayCommand(Clear);
        }

        private WriteableBitmap CreateBitmap(Color color)
        {
            WriteableBitmap bitmap = new WriteableBitmap(BitmapWidth, BitmapHeight, 96, 96, PixelFormats.Bgra32, null);

            int stride = 4 * BitmapWidth;
            byte[] pixels = new byte[stride * BitmapHeight];

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = color.B; // Blue
                pixels[i + 1] = color.G; // Green
                pixels[i + 2] = color.R; // Red
                pixels[i + 3] = color.A; // Alpha
            }

            bitmap.WritePixels(new Int32Rect(0, 0, BitmapWidth, BitmapHeight), pixels, stride, 0);

            return bitmap;
        }

        private void Draw()
        {
            //for (int i = 0; i < 1000; i++)
            //{
            //    DrawRandomSquare();
            //    DrawRandomLine();
            //    if (_textY < BitmapHeight && _textX < BitmapWidth)
            //        DrawRandomText();
            //}
            DrawRandomSquare();
            DrawRandomLine();

            if (_textY < BitmapHeight && _textX < BitmapWidth)
                DrawRandomText();
        }

        private void StartTimer()
        {
            StopTimer();

            _timer = new Timer(1000.0 / Fps);
            _timer.Elapsed += (sender, e) => 
            {
                Application.Current.Dispatcher.Invoke(() =>
                {   
                    Draw();
                });
            };
            _timer.Start();
        }

        private void StopTimer()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
                _timer = null;
            }
        }

        private void Clear()
        {
            Bitmap = CreateBitmap(Colors.AliceBlue);
            _textX = BitmapWidth / 3 * 2;
            _textY = 0;
        }

        private void DrawRandomSquare()
        {
            int regionWidth = BitmapWidth / 3;
            int length = _random.Next(10, 40);
            int withd = _random.Next(10, 40);
            int x = _random.Next(0, regionWidth - length);
            int y = _random.Next(0, BitmapHeight - withd);

            int stride = 4 * regionWidth;
            byte[] pixels = new byte[stride * BitmapHeight];

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = (byte)_random.Next(0, 256);     // Blue
                pixels[i + 1] = (byte)_random.Next(0, 256); // Green
                pixels[i + 2] = (byte)_random.Next(0, 256); // Red
                pixels[i + 3] = 255;                          // Alpha
            }

            Bitmap.WritePixels(new Int32Rect(x, y, withd, length), pixels, stride, 0);
        }

        private void DrawRandomLine()
        {
            int regionWidth = BitmapWidth / 3;
            int offset = regionWidth;

            int x = _random.Next(regionWidth, regionWidth + offset);
            int yStart = _random.Next(BitmapHeight);
            int yEnd = _random.Next(BitmapHeight);

            if (yStart > yEnd)
            {
                int temp = yStart;
                yStart = yEnd;
                yEnd = temp;
            }

            int withd = 1;
            int length = yEnd - yStart + 1;
            int stride = 4;

            byte[] pixels = new byte[length * stride];
            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 0;
                pixels[i + 1] = 0;
                pixels[i + 2] = 0;
                pixels[i + 3] = 255;
            }   

            Bitmap.WritePixels(new Int32Rect(x, yStart, withd, length), pixels, stride, 0);
        }

        private void DrawRandomText()
        {
            int regionWidth = BitmapWidth / 3;
            int offset = regionWidth * 2;

            string text = new Guid().ToString().Substring(0, 6);

            var formattedText = new FormattedText(
                text,
                System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                new Typeface("Arial"),
                18,
                Brushes.Black
            );

            // Draw text into a temporary DrawingVisual
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawText(formattedText, new Point(0, 0));
            }

            // Render just the text into a small bitmap
            int textWidth = (int)Math.Ceiling(formattedText.Width);
            int textHeight = (int)Math.Ceiling(formattedText.Height);

            var rtb = new RenderTargetBitmap(textWidth, textHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);

            // Copy only the text pixels into the existing bitmap at desired location
            int x = _textX + 5; // 5px padding from left of the region
            int y = _textY;

            if (_textY + textHeight > BitmapHeight)
            {
                _textY = 0; // reset to top if we run out of space
                _textX += textWidth;
            }

            byte[] pixels = new byte[textWidth * textHeight * 4];
            rtb.CopyPixels(pixels, textWidth * 4, 0);

            if (x < 0 || y < 0 || x + textWidth > BitmapWidth || y + textHeight > BitmapHeight)
            {
                return; // skip drawing because it would go outside
            }

            Bitmap.WritePixels(
                new Int32Rect(x, y, textWidth, textHeight),
                pixels,
                textWidth * 4,
                0
            );

            _textY += textHeight + 5; 
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
