using MaterialDesignThemes.Wpf;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace MegaWord_Slash
{
    public partial class TestWindow : Window
    {

        public TestWindow()
        {
            InitializeComponent();

        }

        private async void ShowLoadingDialog_Click(object sender, RoutedEventArgs e)
        {
            // 创建初始加载内容
            var loadingContent = new StackPanel
            {
                Margin = new Thickness(16),
                HorizontalAlignment = HorizontalAlignment.Center,
                Orientation = Orientation.Horizontal,
                Children =
        {
            new ProgressBar
            {
                Style = (Style)FindResource("MaterialDesignCircularProgressBar"),
                IsIndeterminate = true,
                Width = 25,
                Height = 25,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            },
            new TextBlock
            {
                Text = "请稍等...",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            }
        }
            };

            // 创建失败提示内容
            var failContent = new StackPanel
            {
                Margin = new Thickness(16),
                HorizontalAlignment = HorizontalAlignment.Center,
                Orientation = Orientation.Horizontal,
                Children =
        {
            new MaterialDesignThemes.Wpf.PackIcon
            {
                Kind = MaterialDesignThemes.Wpf.PackIconKind.CheckCircleOutline,
                Width = 25,
                Height = 25,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brushes.Green
            },
            new TextBlock
            {
                Text = "成功！",
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brushes.Green
            }
        }
            };

            // 显示初始加载弹窗
            var dialogSession = await DialogHost.Show(loadingContent, delegate (object dialogSender, DialogOpenedEventArgs args)
            {
                // 3秒后更新内容为失败提示
                Task.Delay(3000).ContinueWith(t =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        // 更新弹窗内容
                        args.Session.UpdateContent(failContent);

                        // 再等2秒后自动关闭
                        Task.Delay(2000).ContinueWith(_ =>
                        {
                            Dispatcher.Invoke(() => args.Session.Close());
                        });
                    });
                });
            });
        }
    }
}