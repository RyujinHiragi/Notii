using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Windows.Media.Control;

namespace Noti
{
    public partial class MainWindow : Window
    {
        private GlobalSystemMediaTransportControlsSessionManager? _manager;
        private GlobalSystemMediaTransportControlsSession? _session;
        private bool _isPlaying;
        private bool _isCollapsed = false;
        private bool _isConfigOpen = false;

        public MainWindow()
        {
            InitializeComponent();
            this.Left = SystemParameters.WorkArea.Width - 460;
            this.Top = 50;
            Loaded += async (s, e) => await InicializarMediaAsync();
        }

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left) this.DragMove();
        }

        private void CloseApp_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

        private void TogglePanel_Click(object sender, MouseButtonEventArgs e)
        {
            if (MainBorder == null || WindowTranslate == null) return;
            double targetX = _isCollapsed ? 0 : MainBorder.ActualWidth;
            DoubleAnimation anim = new DoubleAnimation(targetX, TimeSpan.FromMilliseconds(400))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            anim.Completed += (s, ev) => {
                _isCollapsed = !_isCollapsed;
                if (ArrowText != null) ArrowText.Text = _isCollapsed ? "›" : "‹";
            };
            WindowTranslate.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void ToggleConfig_Click(object sender, RoutedEventArgs e)
        {
            if (ConfigPanel == null) return;
            double targetWidth = _isConfigOpen ? 0 : 180;
            DoubleAnimation anim = new DoubleAnimation(targetWidth, TimeSpan.FromMilliseconds(300))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            ConfigPanel.BeginAnimation(WidthProperty, anim);
            _isConfigOpen = !_isConfigOpen;
        }

        private void ScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (MainContainer != null)
                MainContainer.LayoutTransform = new ScaleTransform(e.NewValue, e.NewValue);
        }

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (MainBorder != null) MainBorder.Opacity = e.NewValue;
        }

        private void ChangeColor_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && TabBorder != null && PlayPauseButton != null)
            {
                TabBorder.Background = btn.Background;
                PlayPauseButton.Background = btn.Background;
            }
        }

        // --- LÓGICA DE MEDIA ---
        private async Task InicializarMediaAsync()
        {
            try {
                _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
                _manager.CurrentSessionChanged += async (s, e) => 
                    await Dispatcher.InvokeAsync(() => CargarSesionAsync(_manager.GetCurrentSession()));
                await CargarSesionAsync(_manager.GetCurrentSession());
            } catch { }
        }

        private async Task CargarSesionAsync(GlobalSystemMediaTransportControlsSession session)
        {
            if (_session != null) {
                _session.MediaPropertiesChanged -= Session_MediaPropertiesChanged;
                _session.PlaybackInfoChanged -= Session_PlaybackInfoChanged;
            }
            _session = session;
            if (_session == null) return;
            _session.MediaPropertiesChanged += Session_MediaPropertiesChanged;
            _session.PlaybackInfoChanged += Session_PlaybackInfoChanged;
            await ActualizarUIAsync();
        }

        private async void Session_MediaPropertiesChanged(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e)
            => await Dispatcher.InvokeAsync(ActualizarUIAsync);

        private void Session_PlaybackInfoChanged(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e)
        {
            Dispatcher.Invoke(() => {
                _isPlaying = s.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                UpdatePlayIcon();
            });
        }

        private async Task ActualizarUIAsync()
        {
            if (_session == null) return;
            var media = await _session.TryGetMediaPropertiesAsync();
            TituloText.Text = media.Title ?? "Sin reproducción";
            ArtistaText.Text = media.Artist ?? "—";
            _isPlaying = _session.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            UpdatePlayIcon();

            if (media.Thumbnail != null && CaratulaImage != null) {
                try {
                    using var stream = await media.Thumbnail.OpenReadAsync();
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.StreamSource = stream.AsStreamForRead();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    CaratulaImage.Source = bmp;
                } catch { }
            }
        }

        private void UpdatePlayIcon()
        {
            if (PlayPauseButton == null) return;
            var playIcon = PlayPauseButton.Template.FindName("PlayIcon", PlayPauseButton) as FrameworkElement;
            var pauseIcon = PlayPauseButton.Template.FindName("PauseIcon", PlayPauseButton) as FrameworkElement;
            if (playIcon != null && pauseIcon != null) {
                playIcon.Visibility = _isPlaying ? Visibility.Collapsed : Visibility.Visible;
                pauseIcon.Visibility = _isPlaying ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private async void PlayPause_Click(object sender, RoutedEventArgs e)
        {
            if (_session == null) return;
            if (_isPlaying) await _session.TryPauseAsync(); else await _session.TryPlayAsync();
        }

        private async void Prev_Click(object sender, RoutedEventArgs e) { if (_session != null) await _session.TrySkipPreviousAsync(); }
        private async void Next_Click(object sender, RoutedEventArgs e) { if (_session != null) await _session.TrySkipNextAsync(); }
    }
}