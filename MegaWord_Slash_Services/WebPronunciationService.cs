using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Threading;

namespace MegaWord_Slash_Services
{
    public class WebPronunciationService
    {
        private readonly HttpClient _httpClient;

        // 添加事件用于显示Snackbar消息
        public event Action<string> ShowMessage;

        public WebPronunciationService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        private void OnShowMessage(string message)
        {
            ShowMessage?.Invoke(message);
        }

        public async Task PlayWordFromYoudao(string word)
        {
            try
            {
                string url = $"http://dict.youdao.com/dictvoice?audio={Uri.EscapeDataString(word)}&type=1";
                var audioData = await _httpClient.GetByteArrayAsync(url);

                string tempFile = Path.GetTempFileName() + ".mp3";
                File.WriteAllBytes(tempFile, audioData);

                // 在UI线程中创建和操作MediaPlayer
                var mediaPlayer = new MediaPlayer();
                mediaPlayer.Open(new Uri(tempFile));
                mediaPlayer.Play();

                // 使用异步延迟，避免跨线程问题
                _ = Task.Run(async () =>
                {
                    await Task.Delay(3000);

                    // 通过Dispatcher回到UI线程
                    await Dispatcher.CurrentDispatcher.InvokeAsync(() =>
                    {
                        mediaPlayer.Close();
                        File.Delete(tempFile);
                    });
                });

                //OnShowMessage("正在播放发音："+word);
            }
            catch (Exception ex)
            {
                OnShowMessage($"发音播放失败: {ex.Message}");
            }
        }
    }
}