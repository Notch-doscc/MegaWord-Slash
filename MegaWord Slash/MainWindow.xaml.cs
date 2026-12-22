using MaterialDesignThemes.Wpf;
using MegaWord_Slash.Server;
using MegaWord_Slash_Model;
using MegaWord_Slash_Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using static MegaWord_Slash_Services.SmartLearningService;

namespace MegaWord_Slash
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private string _currentWord = null;
        private string _currentTranslation = null;
        private int _currentBookId = 0;
        private bool _currentEditAble = false;
        private int _dailyStudyGoal = 0; 
        private int _dailyReviewGoal = 0;
        private bool _logined = false;
        private int _rankPageIndex = 1;
        private int _rankPageSize = 10;
        private int _rankTotalCount = 0;
        public MainWindow()
        {

            InitializeComponent();
            InitializeNavigation();
            ShowRandomQuote();
            // 初始化发音服务
            _pronunciationService = new WebPronunciationService();
            _pronunciationService.ShowMessage += ShowSnackbar;  // 绑定消息事件

            _settingsService = new SettingsService();
            _userConfigService = new UserConfigService();
            _learningService = new SmartLearningService();

            // 注册事件
            Loaded += MainWindow_Loaded;
            Closing += MainWindow_Closing;

        }
        private readonly MegaWordService _webService = new MegaWordService();
        // 实现接口所需的事件
        public event PropertyChangedEventHandler PropertyChanged;

        private readonly SettingsService _settingsService;
        private AppSettings _appSettings;

        private readonly UserConfigService _userConfigService;
        private UserConfig _userConfig;


        private readonly SmartLearningService _learningService;
        private Question _currentQuestion;

        private ObservableCollection<WordItem> _wordItems = new ObservableCollection<WordItem>();

        //发音准备
        private readonly WebPronunciationService _pronunciationService;

        // 页面历史栈 - 最简单的实现
        private Stack<string> _pageHistory = new Stack<string>();

        // 页面映射字典
        private Dictionary<string, UIElement> _pageMap;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        //复制到剪切板
        public void CopyToClipboard(string text)
        {
            try
            {
                // 处理空值情况
                if (string.IsNullOrEmpty(text))
                {
                    text = "空";
                }

                // 复制到剪贴板
                Clipboard.SetText(text);

                // 显示成功消息
                ShowSnackbar($"复制成功：{text}");
            }
            catch (Exception ex)
            {
                ShowSnackbar($"复制失败: {ex.Message}");
            }
        }

        private async void Need_Login()
        {
            _pageHistory.Clear();
            NavigateTo("WelcomePage");
            BackButton.Visibility = Visibility.Collapsed;
            Setting_button.Visibility = Visibility.Collapsed;
            TranslationButton.Visibility = Visibility.Collapsed;
            _logined = false;
            User_button.ToolTip = "登录";
            User_icon.Kind = MaterialDesignThemes.Wpf.PackIconKind.User;
        }
        private async void Finish_Login()
        {
            _pageHistory.Clear();
            NavigateTo("MainPage");
            BackButton.Visibility = Visibility.Collapsed;
            Setting_button.Visibility = Visibility.Visible;
            ApplyCurrentSettings();
            _userConfig = await _userConfigService.LoadUserConfigAsync();
            await _learningService.InitializeLearningStateAsync(_userConfig.UserID);
            var stats = await _learningService.GetDailyStatsAsync(_userConfig.UserID);
            UpdateMainPage(stats);
            _logined = true;
            User_button.ToolTip = "退出登录";
            User_icon.Kind = MaterialDesignThemes.Wpf.PackIconKind.UserBlock;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // 加载设置
                _appSettings = await _settingsService.LoadSettingsAsync();
                // 加载用户配置
                _userConfig = await _userConfigService.LoadUserConfigAsync();
                // 自动登录（如果记住密码）
                if (_userConfig.RememberMe)
                {
                    await Task.Delay(1);
                    await ShowLoadingDialogAsync(AutoLoginAsync, "请稍候，自动登录中...",true,true,true);
                    return;
                   
                }

                Need_Login();
                // 检查是否是初次使用
                if (_settingsService.IsFirstTimeUse())
                {
                    //初次使用
                }
                
            }
            catch (Exception ex)
            {
                ShowSnackbar($"加载设置失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 自动登录
        /// </summary>
        private async Task<OperationResult> AutoLoginAsync()
        {
            try
            {
                var userResult = await _webService.GetUserById(_userConfig.UserID);

                if (userResult.Success && userResult.User != null)
                {
                    string userPasswordHash = userResult.User.PasswordHash;
                    bool loginSuccess = _userConfigService.VerifyPassword(userPasswordHash, _userConfig.PasswordHash);

                    if (loginSuccess)
                    {
                        Finish_Login();
                        ShowSnackbar($"自动登录成功！欢迎您：{userResult.User.Username}");
                        _userConfig = await _userConfigService.LoadUserConfigAsync();
                        return new OperationResult
                        {
                            Success = true,
                            Message = "自动登录成功"
                        };
                    }
                    else
                    {
                        Need_Login();
                        ShowSnackbar("自动登录失败");
                        return new OperationResult
                        {
                            Success = false,
                            Message = "自动登录失败"
                        };
                    }
                }
                else
                {
                    Need_Login();
                    ShowSnackbar("自动登录失败");
                    return new OperationResult
                    {
                        Success = false,
                        Message = "自动登录失败"
                    };
                }
            }
            catch (Exception ex)
            {
                Need_Login();
                ShowSnackbar($"自动登录失败：{ex.Message}");
                return new OperationResult
                {
                    Success = false,
                    Message = $"自动登录失败：{ex.Message}"
                };
            }
        }
        
        private async Task<OperationResult> GetUserStudyGoalsAsync()
        {
            try
            {

                var userResult = await _webService.GetUserById(_userConfig.UserID);

                if (userResult.Success && userResult.User != null)
                {
                    string userPasswordHash = userResult.User.PasswordHash;
                    bool loginSuccess = _userConfigService.VerifyPassword(userPasswordHash, _userConfig.PasswordHash);
                    if (loginSuccess)
                    {
                        _dailyStudyGoal = userResult.User.DailyGoal;
                        _dailyReviewGoal = userResult.User.ReviewGoal;
                        DailyGoalTextBox.Text = _dailyStudyGoal.ToString();
                        ReviewGoalTextBox.Text = _dailyReviewGoal.ToString();



                        return new OperationResult
                        {
                            Success = true,
                            Message = "获取学习目标成功"
                        };
                    }
                    else
                    {
                        return new OperationResult
                        {
                            Success = false,
                            Message = "用户信息校验失败"
                        };
                    }
                }
                else
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "获取用户信息失败"
                    };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"获取学习目标失败：{ex.Message}"
                };
            }
        }
        private async Task<OperationResult> SetUserStudyGoalsAsync(int dailyGoal, int reviewGoal)
        {
            try
            {
                // 验证学习目标
                if (dailyGoal <= 0 || dailyGoal > 9999)
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "每日学习目标必须在1-9999之间"
                    };
                }

                // 验证复习目标
                if (reviewGoal <= 0 || reviewGoal > 9999)
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "每日复习目标必须在1-9999之间"
                    };
                }


                var updateResult = await _webService.UpdateUserGoals(_userConfig.UserID, dailyGoal, reviewGoal);

                if (updateResult.Success)
                {
                    await _learningService.InitializeLearningStateAsync(_userConfig.UserID);
                    var stats = await _learningService.GetDailyStatsAsync(_userConfig.UserID);
                    UpdateMainPage(stats);

                    return new OperationResult
                    {
                        Success = true,
                        Message = "学习目标设置成功"
                    };
                }
                else
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = updateResult.Message ?? "设置失败"
                    };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"设置学习目标失败：{ex.Message}"
                };
            }
        }





        private async void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            try
            {
                // 保存设置
                await _settingsService.SaveSettingsAsync(_appSettings);
                ShowSnackbar("设置已保存");
            }
            catch (Exception ex)
            {
                ShowSnackbar($"保存设置失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 应用设置
        /// </summary>
        private void ApplyCurrentSettings()
        {
            if (_appSettings.AutoPlaySound)
            {
                if (AutoPlaySoundToggleButton != null)
                    AutoPlaySoundToggleButton.IsChecked = true;
            }
            else
            {
                if (AutoPlaySoundToggleButton != null)
                    AutoPlaySoundToggleButton.IsChecked = false;
            }
            if (_appSettings.EnableSoundEffects)
            {
                if (SoundEffectsToggleButton != null)
                    SoundEffectsToggleButton.IsChecked = true;
            }
            else
            {
                if (SoundEffectsToggleButton != null)
                    SoundEffectsToggleButton.IsChecked = false;
            }
            if (_appSettings.EnableTranslation)
            {
                if (TranslationButton != null)
                    TranslationButton.Visibility = Visibility.Visible;
                if (TranslationToggleButton != null)
                    TranslationToggleButton.IsChecked = true;
            }
            else
            {
                if (TranslationButton != null)
                    TranslationButton.Visibility = Visibility.Hidden;
                if (TranslationToggleButton != null)
                    TranslationToggleButton.IsChecked = false;
            }
            if (_appSettings.ShowScoreRanking)
            {
                if (RankingButton != null)
                    RankingButton.Visibility = Visibility.Visible;
                if(RankingToggleButton != null)
                    RankingToggleButton.IsChecked = true;
            }
            else
            {
                if (RankingButton != null)
                    RankingButton.Visibility = Visibility.Hidden;
                if (RankingToggleButton != null)
                    RankingToggleButton.IsChecked = false;
            }
        }

        /// <summary>
        /// 修改设置方法
        /// </summary>
        private async void ChangeSettingAutoPlaySound()
        {
            _appSettings.AutoPlaySound = !_appSettings.AutoPlaySound;

            // 保存更改
            await _settingsService.SaveSettingsAsync(_appSettings);
        }
        private async void ChangeSettingEnableSoundEffects()
        {
            _appSettings.EnableSoundEffects = !_appSettings.EnableSoundEffects;

            // 保存更改
            await _settingsService.SaveSettingsAsync(_appSettings);
        }


        private async void ChangeSettingEnableTranslation()
        {
            _appSettings.EnableTranslation = !_appSettings.EnableTranslation;

            // 保存更改
            await _settingsService.SaveSettingsAsync(_appSettings);
        }
        private async void ChangeSettingShowScoreRanking()
        {
            _appSettings.ShowScoreRanking = !_appSettings.ShowScoreRanking;

            // 保存更改
            await _settingsService.SaveSettingsAsync(_appSettings);
        }

        private readonly List<(string quote, string author)> _quotes = new List<(string, string)>
        {
            ("学如逆水行舟，不进则退。", "《增广贤文》"),
            ("读书破万卷，下笔如有神。", "杜甫"),
            ("知识就是力量。", "弗朗西斯·培根"),
            ("学习永远不晚。", "高尔基"),
            ("温故而知新，可以为师矣。", "孔子"),
            ("业精于勤，荒于嬉；行成于思，毁于随。", "韩愈"),
            ("千里之行，始于足下。", "老子"),
            ("学习是劳动，是充满思想的劳动。", "乌申斯基")
        };
        private void ShowRandomQuote()
        {
            var random = new Random();
            var quote = _quotes[random.Next(_quotes.Count)];

            QuoteText.Text = quote.quote;
            QuoteAuthor.Text = $"—— {quote.author}";
        }
   

        /// <summary>
        /// 初始化学习会话
        /// </summary>
        private async void InitializeLearningSession(int userId)
        {
            try
            {
                await Task.Delay(1);
                await _learningService.InitializeAsync(userId);
                await LoadNextQuestionAsync(userId);

            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 加载下一个题目
        /// </summary>
        private async Task LoadNextQuestionAsync(int userId)
        {
            try
            {
                var stats = await _learningService.GetDailyStatsAsync(userId);

                // 2. 更新进度条
                UpdateProgressDisplay(stats);
                UpdateMainPage(stats);

                if (_userConfig != null)
                {
                    var (question, isReview) = await _learningService.GetNextQuestionAsync(_userConfig.UserID);
                    _currentQuestion = question;
                    if (_currentQuestion == null)
                    {
                        _currentWord = null;
                        _currentTranslation = null;
                        ShowCompletionMessage(stats);
                        return;
                    }
                    else
                    {
                        _currentWord = _currentQuestion.Word.English;
                        _currentTranslation = _currentQuestion.Word.Chinese;
                        UpdateWordPage();
                    }


                    // 更新界面显示
                    UpdateQuestionDisplay(_currentQuestion);
                    if(_appSettings.AutoPlaySound)
                    await _pronunciationService.PlayWordFromYoudao(_currentWord);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载题目失败: {ex.Message}");
            }
        }

        private void UpdateWordPage()
        {
            WordEnglishTextBlock.Text = _currentWord;
            WordTranslationTextBlock.Text = _currentTranslation;
        }
        private void UpdateMainPage(DailyStats stats)
        {
            if (stats.ReviewProgress < stats.ActualReviewCount)
            {
                ReviewProgressTextBlock.Foreground = Brushes.Red;
                StudyProgressTextBlock.ClearValue(TextBlock.ForegroundProperty);
            }
            else if (stats.StudyProgress < stats.ActualStudyCount)
            {
                ReviewProgressTextBlock.ClearValue(TextBlock.ForegroundProperty);
                StudyProgressTextBlock.Foreground = Brushes.Red;
            }
            else
            {
                ReviewProgressTextBlock.ClearValue(TextBlock.ForegroundProperty);
                StudyProgressTextBlock.ClearValue(TextBlock.ForegroundProperty);
            }

            ReviewProgressTextBlock.Text = $"{stats.ReviewProgress} / {stats.ActualReviewCount}";
            StudyProgressTextBlock.Text = $"{stats.StudyProgress} / {stats.ActualStudyCount}";
        }

        /// <summary>
        /// 更新题目显示
        /// </summary>
        private void UpdateQuestionDisplay(Question question)
        {
            // 根据题目类型显示不同内容
            switch (question.Type)
            {
                case QuestionType.EnglishToChinese:
                    EnglishWord.Text = $"{question.Word.English}";
                    break;
                case QuestionType.ChineseToEnglish:
                    EnglishWord.Text = $"{question.Word.Chinese}";
                    break;
                default:
                    EnglishWord.Text = question.QuestionText;
                    break;
            }


            // 设置选项（简化版，实际应该随机排序）
            if (question.Options.Count >= 4)
            {
                Option_A.Content = question.Options[0];
                Option_B.Content = question.Options[1];
                Option_C.Content = question.Options[2];
                Option_D.Content = question.Options[3];
            }
            else
            {
                // 如果没有提供选项，使用默认选项
                Option_A.Content = question.CorrectAnswer;
                Option_B.Content = "选项B";
                Option_C.Content = "选项C";
                Option_D.Content = "选项D";
            }

            // 启用所有选项按钮
            SetOptionsEnabled(true);
        }


        private async void SkipWord()
        {
            SetOptionsEnabled(false);
            try
            {
                var result = await _learningService.SkipCurrentWordAsync(_userConfig.UserID,_currentQuestion.IsReview);
                await Task.Delay(1500); // 1.5秒后显示下一题
                await SlideOutAnimation(true);
                await LoadNextQuestionAsync(_userConfig.UserID);
                await SlideInAnimation(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"错误: {ex.Message}");
                SetOptionsEnabled(true); // 重新启用选项}
            }
        }

        /// <summary>
        /// 选项点击事件（四个按钮共用）
        /// </summary>
        private async void Option_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button == null || _currentQuestion == null) return;

            // 禁用选项防止重复点击
            SetOptionsEnabled(false);

            string userAnswer = button.Content.ToString();
            bool isCorrect = userAnswer == _currentQuestion.CorrectAnswer;
            if (isCorrect)
                PlaySound("Correct");
            else
                PlaySound("Wrong");

            try
            {
                var originalStyles = SaveOriginalStyles();
                HighlightAnswerSimple(button, isCorrect);
                // 提交答案
                var result = await _learningService.SubmitAnswerAsync(_userConfig.UserID, userAnswer, isCorrect, _currentQuestion.IsReview);


                // 延迟后加载下一题
                await Task.Delay(1500); // 1.5秒后显示下一题
                RestoreOriginalStyles(originalStyles);
                await SlideOutAnimation(true);
                await LoadNextQuestionAsync(_userConfig.UserID);
                await SlideInAnimation(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"提交答案失败: {ex.Message}");
                SetOptionsEnabled(true); // 重新启用选项
            }
        }

        /// <summary>
        /// 保存所有按钮的原始样式
        /// </summary>
        private Dictionary<Button, (Brush Background, Brush Foreground)> SaveOriginalStyles()
        {
            var styles = new Dictionary<Button, (Brush Background, Brush Foreground)>();
            foreach (Button btn in new[] { Option_A, Option_B, Option_C, Option_D })
            {
                styles[btn] = (btn.Background, btn.Foreground);
            }
            return styles;
        }

        /// <summary>
        /// 还原所有按钮的原始样式
        /// </summary>
        private void RestoreOriginalStyles(Dictionary<Button, (Brush Background, Brush Foreground)> originalStyles)
        {
            foreach (var kvp in originalStyles)
            {
                kvp.Key.Background = kvp.Value.Background;
                kvp.Key.Foreground = kvp.Value.Foreground;
            }
        }

        /// <summary>
        /// 简化版高亮
        /// </summary>
        private void HighlightAnswerSimple(Button selectedButton, bool isCorrect)
        {
            // 用户选择的答案
            selectedButton.Background = isCorrect ? Brushes.LightGreen : Brushes.LightPink;
            selectedButton.Foreground = isCorrect ? Brushes.DarkGreen : Brushes.DarkRed;

            // 正确答案（如果答错了，需要显示正确答案）
            if (!isCorrect)
            {
                foreach (Button btn in new[] { Option_A, Option_B, Option_C, Option_D })
                {
                    if (btn.Content?.ToString() == _currentQuestion.CorrectAnswer)
                    {
                        btn.Background = Brushes.LightGreen;
                        btn.Foreground = Brushes.DarkGreen;
                        break;
                    }
                }
            }
        }
  
      

        /// <summary>
        /// 更新进度显示
        /// </summary>
        private void UpdateProgressDisplay(DailyStats stats)
        {
            // 更新进度条或文本显示
            ProgressBar.Value = stats.ActualCompletionRate * 100;
            StatusText.Text = $"{stats.TotalProgress}";
            TotalText.Text = $"{stats.ActualReviewCount+stats.ActualStudyCount}";
        }

        /// <summary>
        /// 设置选项按钮的启用状态
        /// </summary>
        private void SetOptionsEnabled(bool enabled)
        {
            Option_A.IsEnabled = enabled;
            Option_B.IsEnabled = enabled;
            Option_C.IsEnabled = enabled;
            Option_D.IsEnabled = enabled;
            SlashWordButton.IsEnabled = enabled;
            UnknownWordButton.IsEnabled = enabled;
            SkipWordButton.IsEnabled = enabled;
        }

        /// <summary>
        /// 显示完成消息
        /// </summary>
        private void ShowCompletionMessage(DailyStats stats)
        {
            _pageHistory.Pop();
            string message = $"{(stats.ReviewProgress+stats.StudyProgress)}个单词";
            StudyOverTextBlock.Text = message;
            NavigateTo("StudyCompletePage");
        }

        /// <summary>
        /// 导航相关方法（翻页）
        /// </summary>
        // 初始化导航系统
        private void InitializeNavigation()
        {
            // 初始化页面映射
            _pageMap = new Dictionary<string, UIElement>
        {
            { "WelcomePage", WelcomePage },
            { "MainPage", MainPage },
            { "TestPage", TestPage },
            { "WordPage", WordPage },
            { "SetPage", SetPage },
            { "SetWordPage", SetWordPage },
            { "SetStudyPage", SetStudyPage },
            { "WordLibraryViewPage",WordLibraryViewPage },
            { "TranslationPage", TranslationPage },
            { "StudyCompletePage",StudyCompletePage },
            { "RankingPage", RankingPage },



        };

            // 设置初始页面
            NavigateTo("MainPage");
        }
        // 核心导航方法 - 跳转到指定页面
        public void NavigateTo(string pageName)
        {
            if (!_pageMap.ContainsKey(pageName)) return;

            // 添加到历史记录
            _pageHistory.Push(pageName);

            // 切换页面
            SwitchToPage(pageName);
        }

        // 返回上一页
        public void NavigateBack()
        {
            if (_pageHistory.Count > 1)
            {
                string currentPage = _pageHistory.Peek();//获取当前页
                _pageHistory.Pop(); // 移除当前页面
                string previousPage = _pageHistory.Peek(); // 获取上一页
                if(!(_appSettings.EnableTranslation)&& previousPage== "TranslationPage")
                {
                    _pageHistory.Pop();
                    NavigateBack();
                }
                else if(previousPage == currentPage)
                {
                    NavigateBack(); // 递归调用自身
                }
                else
                {
                    SwitchToPage(previousPage);
                }
            }
        }

        //回到首页
        public void NavigateToHome()
        {
            _pageHistory.Clear();
            _pageHistory.Push("MainPage");
            SwitchToPage("MainPage");
        }

        // 页面切换动画
        private void SwitchToPage(string pageName)
        {

            PlaySound("Click");
            // 隐藏所有页面
            foreach (var page in _pageMap.Values)
            {
                page.Visibility = Visibility.Collapsed;
            }

            // 显示目标页面并淡入动画
            if (_pageMap.TryGetValue(pageName, out UIElement targetPage))
            {
                targetPage.Visibility = Visibility.Visible;
                targetPage.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromSeconds(0.3)));
                if(pageName == "MainPage"|| pageName == "WelcomePage")
                {
                    BackButton.Visibility = Visibility.Collapsed;
                }
                else
                {
                    BackButton.Visibility = Visibility.Visible;
                }
            }
        }



        // 滑出动画（小位移淡出）
        private async Task SlideOutAnimation(bool slideToRight)
        {
            if (WordCardBorder == null) return;

            try
            {
                // 确保RenderTransform存在
                var transform = WordCardBorder.RenderTransform as TranslateTransform;
                if (transform == null)
                {
                    transform = new TranslateTransform();
                    WordCardBorder.RenderTransform = transform;
                    WordCardBorder.RenderTransformOrigin = new Point(0.5, 0.5);
                }

                // 小位移：10像素
                double endX = slideToRight ? 10 : -10;

                var slideOut = new DoubleAnimation
                {
                    From = 0,
                    To = endX,
                    Duration = TimeSpan.FromSeconds(0.3),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };

                var fadeOut = new DoubleAnimation
                {
                    From = 1.0,
                    To = 0.0, // 完全透明（消失）
                    Duration = TimeSpan.FromSeconds(0.3),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };

                // 应用动画
                transform.BeginAnimation(TranslateTransform.XProperty, slideOut);
                WordCardBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);

                // 等待动画完成
                await Task.Delay(350);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"滑出动画错误: {ex.Message}");
            }
        }

        // 滑入动画（小位移淡入）
        private async Task SlideInAnimation(bool slideFromRight)
        {
            if (WordCardBorder == null) return;

            try
            {
                // 确保RenderTransform存在
                var transform = WordCardBorder.RenderTransform as TranslateTransform;
                if (transform == null)
                {
                    transform = new TranslateTransform();
                    WordCardBorder.RenderTransform = transform;
                    WordCardBorder.RenderTransformOrigin = new Point(0.5, 0.5);
                }

                // 小位移：10像素（从反方向开始）
                double startX = slideFromRight ? 10 : -10;
                transform.X = startX;

                // 从完全透明开始
                WordCardBorder.Opacity = 0.0;

                var slideIn = new DoubleAnimation
                {
                    From = startX,
                    To = 0,
                    Duration = TimeSpan.FromSeconds(0.3),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };

                var fadeIn = new DoubleAnimation
                {
                    From = 0.0, // 从完全透明开始
                    To = 1.0,   // 到完全不透明
                    Duration = TimeSpan.FromSeconds(0.3),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
                };

                // 开始动画
                transform.BeginAnimation(TranslateTransform.XProperty, slideIn);
                WordCardBorder.BeginAnimation(UIElement.OpacityProperty, fadeIn);

                // 等待动画完成
                await Task.Delay(350);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"滑入动画错误: {ex.Message}");
            }
        }

        /// <summary>
        /// 弹窗相关方法
        /// </summary>
        //展示弹窗
        private async Task<bool?> ShowConfirmationOptionsAsync(Func<Task<OperationResult>> operation,string questionText, string confirmText, string cancelText)
        {
            PlaySound("Dialog");
            var tcs = new TaskCompletionSource<bool?>();
            DialogSession currentSession = null;

            var content = CreateConfirmationContent(operation,questionText, confirmText, cancelText, tcs, () => currentSession);

            await DialogHost.Show(content, new DialogOpenedEventHandler((sender, args) =>
            {
                currentSession = args.Session;
            }));

            return await tcs.Task;
        }

        private StackPanel CreateConfirmationContent(
            Func<Task<OperationResult>> operation,
            string questionText,
            string confirmText,
            string cancelText,
            TaskCompletionSource<bool?> tcs,
            Func<DialogSession> getSession)
        {
            var panel = new StackPanel
            {
                Margin = new Thickness(20),
                Width = 300
            };

            var questionBlock = new TextBlock
            {
                Text = questionText,
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 20),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            panel.Children.Add(questionBlock);

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 10, 0, 0)
            };

            // 取消按钮
            var cancelButton = new Button
            {
                Content = string.IsNullOrEmpty(cancelText) ? "取消" : cancelText,
                Margin = new Thickness(0, 0, 10, 0),
                Style = (Style)FindResource("MaterialDesignFlatButton")
            };

            cancelButton.Click += (s, e) =>
            {
                try
                {
                    tcs.SetResult(false);
                    getSession()?.Close();
                }
                catch (Exception ex)
                {
                    ShowSnackbar("操作异常：" + ex.Message);
                }
            };
            buttonPanel.Children.Add(cancelButton);

            // 确认按钮
            var confirmButton = new Button
            {
                Content = string.IsNullOrEmpty(confirmText) ? "确定" : confirmText,
                Margin = new Thickness(10, 0, 0, 0),
                Style = (Style)FindResource("MaterialDesignFlatButton")
            };

            confirmButton.Click += async (s, e) =>
            {
                try
                {

                    tcs.SetResult(true);
                    getSession()?.Close();
                    await operation();

                }
                catch (Exception ex)
                {
                    tcs.SetResult(false);
                    getSession()?.Close();
                    ShowSnackbar("操作异常：" + ex.Message);
                }
            };
            buttonPanel.Children.Add(confirmButton);

            panel.Children.Add(buttonPanel);

            return panel;
        }


        // 展示加载弹窗
        private async Task<OperationResult> ShowLoadingDialogAsync(
            Func<Task<OperationResult>> operation,
            string loadingText,
            bool showLoadingDialog = true,    // 是否显示加载弹窗
            bool showSuccessDialog = true,    // 是否显示成功弹窗
            bool showFailureDialog = true)    // 是否显示失败弹窗
        {

            OperationResult result = new OperationResult();
            Exception operationException = null;

            try
            {
                // 如果显示加载弹窗
                if (showLoadingDialog)
                {
                    var loadingContent = CreateDialogContent("Loading", loadingText);

                    await DialogHost.Show(loadingContent, new DialogOpenedEventHandler(async (dialogSender, args) =>
                    {
                        try
                        {
                            result = await operation();
                            await HandleOperationResult(result, args.Session, showSuccessDialog, showFailureDialog);
                        }
                        catch (Exception ex)
                        {
                            operationException = ex;
                            await HandleException(ex, args.Session, showFailureDialog);
                        }
                    }));
                }
                else
                {
                    // 不显示加载弹窗，直接执行操作
                    result = await operation();

                    // 处理结果（不通过弹窗）
                    if (result.Success)
                    {
                        if (showSuccessDialog)
                        {
                            // 显示成功弹窗（独立显示，不经过加载弹窗）
                            await ShowResultDialogAsync("Success", result.Message ?? "操作成功");
                        }
                    }
                    else
                    {
                        if (showFailureDialog)
                        {
                            // 显示失败弹窗（独立显示，不经过加载弹窗）
                            await ShowResultDialogAsync("Failure", result.Message ?? "操作失败");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                operationException = ex;
                if (showFailureDialog)
                {
                    await ShowResultDialogAsync("Failure", $"操作失败：{ex.Message}");
                }
            }

            if (operationException != null)
                throw operationException;

            return result;
        }

        // 处理操作结果（在加载弹窗内）
        private async Task HandleOperationResult(OperationResult result, DialogSession session, bool showSuccessDialog, bool showFailureDialog)
        {
            try { 
            if (result.Success)
            {
                if (showSuccessDialog)
                {
                    PlaySound("Dialog");
                    string displayMessage = string.IsNullOrEmpty(result.Message) ? "操作成功" : result.Message;
                    var successContent = CreateDialogContent("Success", displayMessage);
                    session.UpdateContent(successContent);
                    await Task.Delay(800);
                }
            }
            else
            {
                if (showFailureDialog)
                {
                    PlaySound("Dialog");
                    string displayMessage = string.IsNullOrEmpty(result.Message) ? "操作失败" : result.Message;
                    var failureContent = CreateDialogContent("Failure", displayMessage);
                    session.UpdateContent(failureContent);
                    await Task.Delay(1200);
                }
            }
            if (session != null && !session.IsEnded)
            {
                session.Close();
            }
            }
            catch (Exception)
            {
                try
                {
                    if (session != null && !session.IsEnded)
                    {
                        session.Close();
                    }
                }
                catch
                { }
                throw;
            }
        }

        // 处理异常（在加载弹窗内）
        private async Task HandleException(Exception ex, DialogSession session, bool showFailureDialog)
        {
            if (showFailureDialog)
            {
                var errorContent = CreateDialogContent("Failure", $"操作失败：{ex.Message}");
                session.UpdateContent(errorContent);
                await Task.Delay(1500);
            }
            else
            {
                // 不显示失败弹窗，直接关闭
                session.Close();
            }
        }

        // 显示独立的结果弹窗（不经过加载弹窗）
        private async Task ShowResultDialogAsync(string type, string message)
        {
            PlaySound("Dialog");
            var content = CreateDialogContent(type, message);
            await DialogHost.Show(content);
            await Task.Delay(type == "Success" ? 800 : 1200);
            DialogHost.Close("RootDialog");
        }

        // 创建对话框内容的辅助方法
        private StackPanel CreateDialogContent(string type, string text)
        {
            FrameworkElement icon;
            Brush textColor;

            

            switch (type)
            {
                case "Success":
                    icon = new PackIcon
                    {
                        Kind = PackIconKind.CheckCircleOutline,
                        Width = 25,
                        Height = 25,
                        Margin = new Thickness(0, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.Green
                    };
                    textColor = Brushes.Green;
                    break;
                case "Failure":
                    icon = new PackIcon
                    {
                        Kind = PackIconKind.CloseCircleOutline,
                        Width = 25,
                        Height = 25,
                        Margin = new Thickness(0, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.Red
                    };
                    textColor = Brushes.Red;
                    break;
                default: // Loading
                    icon = new ProgressBar
                    {
                        Style = (Style)FindResource("MaterialDesignCircularProgressBar"),
                        IsIndeterminate = true,
                        Width = 25,
                        Height = 25,
                        Margin = new Thickness(0, 0, 10, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    textColor = Brushes.Black;
                    break;
            }

            return new StackPanel
            {
                Margin = new Thickness(16),
                HorizontalAlignment = HorizontalAlignment.Center,
                Orientation = Orientation.Horizontal,
                Children =
        {
            icon,
            new TextBlock
            {
                Text = text,
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = textColor
            }
        }
            };
        }

        /// <summary>
        /// 提示方法
        /// </summary>
        // 显示简单提示
        private void ShowSnackbar(string message)
        {
            PlaySound("Message");
            MainSnackbar.MessageQueue?.Clear();
            MainSnackbar.MessageQueue?.Enqueue(
                message,
                null,  // 动作按钮文本（如"撤销"）
                null,  // 动作回调
                null,  // 动作参数
                true, // 是否立即显示
                false,  // 是否永远不自动消失    
                TimeSpan.FromSeconds(3));  // 显示时长
        }
        /// <summary>
        /// 音效相关方法
        /// </summary>

        private void PlaySound(string obj)
        {
            if (_appSettings == null || !_appSettings.EnableSoundEffects)
            {
                return;
            }
            else
            {
                try
                {
                    string file = obj + ".mp3";
                    string fullPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources/Sounds", file));

                    var mediaPlayer = new MediaPlayer();
                    mediaPlayer.Open(new Uri(fullPath));
                    mediaPlayer.Play();

                }
                catch (Exception ex)
                {
                    ShowSnackbar($"音效播放失败: {ex.Message}");
                    SystemSounds.Beep.Play();
                }
            }
        }



        /// <summary>
        /// 逻辑执行方法
        /// </summary>>
        //页面切换区域
        private async void ShowLogin_Click(object sender, RoutedEventArgs e)
        {
            //弹出登录弹窗
            var loginWindow = new LoginWindow();
            bool? result = loginWindow.ShowDialog(); // ShowDialog() 返回 bool?

            if (result == true)
            {
                MainWindow_Loaded(sender,e);
            }
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            if (_logined == true)
            {
                var result = await ShowConfirmationOptionsAsync(
                operation: async () => await Task.FromResult(new OperationResult { Success = true }),
                questionText: "是否退出登录？",
                confirmText: "是",
                cancelText: "否"
                );

                if (result == true)
                {
                    try
                    {
                        // 1. 获取应用程序数据路径
                        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                        string appFolder = Path.Combine(appDataPath, "MegaWordSlash");
                        string jsonPath = Path.Combine(appFolder, "userconfig.json");

                        // 2. 检查文件是否存在
                        if (File.Exists(jsonPath))
                        {
                            // 3. 删除文件
                            File.Delete(jsonPath);
                            ShowSnackbar("退出登录成功");
                        }
                        else
                        {
                            ShowSnackbar("出错！");
                        }
                    }
                    catch (Exception ex)
                    {
                        ShowSnackbar($"出错: {ex.Message}");
                    }
                    Need_Login();
                }

            }
            else
            {
                ShowLogin_Click(sender, e);
            }
        }




        private async void Start_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _learningService.InitializeLearningStateAsync(_userConfig.UserID);

                var stats = await _learningService.GetDailyStatsAsync(_userConfig.UserID);

                if (_userConfig != null)
                {
                    var (question, isReview) = await _learningService.GetNextQuestionAsync(_userConfig.UserID);
                    if (question == null)
                    {
                        var result = await ShowConfirmationOptionsAsync(
                                  operation: async () => await Task.FromResult(new OperationResult { Success = true }),
                                  questionText: "本轮已学习完毕，确定要学习下一轮的单词吗？",
                                  confirmText: "确定",
                                  cancelText: "取消"
                              );

                        if (result == true)
                        {

                            await _learningService.InitializeLearningStateAsync(_userConfig.UserID);
                            await _learningService.ResetForReviewSessionAsync(_userConfig.UserID);
                            await _learningService.ResetForNewSessionAsync(_userConfig.UserID);
                            await _learningService.ResetForNextDayAsync();

                            // 5. 初始化学习会话
                            InitializeLearningSession(_userConfig.UserID);
                            NavigateTo("TestPage");
                        }
                    }
                    else
                    {
                        //await _learningService.InitializeLearningStateAsync(_userConfig.UserID);

                        await _learningService.ResetActualWordCountsAsync(_userConfig.UserID);
                        InitializeLearningSession(_userConfig.UserID);
                        NavigateTo("TestPage");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar($"检查进度失败: {ex.Message}");
            }
        }
        
        private async void StartAgain_Click(object sender, RoutedEventArgs e)
        {
            _pageHistory.Clear();
            _pageHistory.Push("MainPage");
            Start_Click(sender, e);
        }
        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigateBack();
        }

        private void ContinueToTestPage_Click(object sender, RoutedEventArgs e)
        {
            NavigateBack();
        }

        private void UnknownWordToWordPage_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("WordPage");
        }

        private void ToSetPage_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("SetPage");
        }
        private async void ToSetStudyPage_Click(object sender, RoutedEventArgs e)
        {
            await ShowLoadingDialogAsync(GetUserStudyGoalsAsync, "正在加载数据...",false,false,true);
            NavigateTo("SetStudyPage");

        }
        private async void ToSetWordPage_Click(object sender, RoutedEventArgs e)
        {
            await ShowLoadingDialogAsync(LoadWordBooksAsync, "正在加载数据...", false, false, true);
            NavigateTo("SetWordPage");
        }

        private async void ToWordLibraryViewPage_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is FrameworkElement element && element.DataContext is WordBook wordBook)
                {
                    int bookId = wordBook.BookID;
                    string bookName = wordBook.BookName;
                    BooksTittle.Text = $"词库管理 - {bookName}";


                    var result = await ShowLoadingDialogAsync(
                        operation: () => LoadWordDataAsync(bookId,false),
                        loadingText: $"正在加载 {bookName} 的单词...",
                        showLoadingDialog: true,
                        showSuccessDialog: false,
                        showFailureDialog: true
                    );

                    if (result.Success)
                    {
                        _currentBookId = bookId;
                        _currentEditAble = false;
                        // 导航到页面
                        NavigateTo("WordLibraryViewPage");
                        WordsItemsControl.Visibility = Visibility.Visible;
                        WordsItemsControlE.Visibility = Visibility.Collapsed;
                        AddWordsToBook.Visibility = Visibility.Hidden;
                    }
                    else
                    {
                        ShowSnackbar($"加载失败: {result.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar($"读取失败: {ex.Message}");
            }
        }


        private async void ToMyWordLibraryViewPage_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int currentUserId = _userConfig.UserID;
                string bookName = MyBookName.Text?.Trim();
                string description = MyBookdesc.Text?.Trim();
                bool isPublic = MyBookIsPublic.IsChecked ?? false;

                // 使用ShowLoadingDialogAsync包装整个流程
                var result = await ShowLoadingDialogAsync(
                    operation: async () =>
                    {
                        // 1. 获取所有词库
                        var wordBooksResult = await _webService.GetWordBooks(null, false);
                        if (!wordBooksResult.Success)
                            return new OperationResult { Success = false, Message = "获取词库失败" };

                        // 2. 查找用户词库
                        var myWordBook = wordBooksResult.WordBooks?.FirstOrDefault(wb => wb.CreatedBy == currentUserId);

                        if (myWordBook == null)
                        {
                            // 用户没有词库，自动创建
                            var createResult = await _webService.AddWordBook(bookName, description, isPublic, currentUserId);
                            if (!createResult.Success)
                                return new OperationResult { Success = false, Message = "创建词库失败" };
                            else
                            {
                                // 创建成功后，自动订阅该词库
                                var subscribeResult = await _webService.SubscribeOrUnsubscribe(currentUserId, createResult.BookID);

                                if (!subscribeResult.Success)
                                {
                                    // 订阅失败，但词库创建成功，可以继续使用
                                    Console.WriteLine($"自动订阅失败: {subscribeResult.Message}");
                                }

                                // 重新获取词库信息
                                wordBooksResult = await _webService.GetWordBooks(null, false);
                                myWordBook = wordBooksResult.WordBooks?.FirstOrDefault(wb => wb.BookID == createResult.BookID);

                                if (myWordBook == null)
                                    return new OperationResult { Success = false, Message = "创建词库后获取信息失败" };
                            }

                            // 重新获取词库信息
                            wordBooksResult = await _webService.GetWordBooks(null, false);
                            myWordBook = wordBooksResult.WordBooks?.FirstOrDefault(wb => wb.BookID == createResult.BookID);

                            if (myWordBook == null)
                                return new OperationResult { Success = false, Message = "创建词库后获取信息失败" };
                        }

                        // 3. 设置标题
                        BooksTittle.Text = $"词库管理 - {myWordBook.BookName}";

                        // 4. 加载单词数据
                        var wordResult = await LoadWordDataAsync(myWordBook.BookID, true);
                        if (!wordResult.Success)
                            return new OperationResult { Success = false, Message = $"加载单词失败: {wordResult.Message}" };

                        // 5. 设置全局变量
                        _currentBookId = myWordBook.BookID;
                        _currentEditAble = true;

                        return new OperationResult { Success = true, Message = "加载成功" };
                    },
                    loadingText: "正在加载您的词库...",
                    showLoadingDialog: true,
                    showSuccessDialog: false,
                    showFailureDialog: true
                );

                if (result.Success)
                {
                    // 导航到页面
                    NavigateTo("WordLibraryViewPage");
                    WordsItemsControl.Visibility = Visibility.Collapsed;
                    WordsItemsControlE.Visibility = Visibility.Visible;
                    AddWordsToBook.Visibility = Visibility.Visible;
                }
                else
                {
                    ShowSnackbar(result.Message);
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar($"读取失败: {ex.Message}");
            }
        }


        private void ToTranslationPage_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("TranslationPage");
        }
        private void ToStudyCompletePage_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo("StudyCompletePage");
        }
        private void ToHome_Click(object sender, RoutedEventArgs e)
        {
            NavigateToHome();
        }







        
        private async void PronunciationButton_Click(object sender, RoutedEventArgs e)
        {
            await _pronunciationService.PlayWordFromYoudao(_currentWord);
        }

        private async void ShowExampleButton_Click(object sender, RoutedEventArgs e)
        {
            // 不指定标识符，使用默认的DialogHost
            await DialogHost.Show(new example());
        }

        private void AccountMenu_Click(object sender, RoutedEventArgs e)
        {
            var PersonalPage = new PersonalPage();
            bool? result = PersonalPage.ShowDialog(); // ShowDialog() 返回 bool?

            if (result == true)
            {
                MainWindow_Loaded(sender, e);
            }
        }





        private async void SlashWord_Click(object sender, RoutedEventArgs e)
        {
            int userId = _userConfig.UserID;
            var currentWord = _learningService.GetCurrentWord(false);
            if (currentWord == null)
            {
                // 2. 如果没有学习单词，尝试获取复习单词
                currentWord = _learningService.GetCurrentWord(true);
            }

            if (currentWord == null)
            {
                ShowSnackbar("斩杀单词失败");
                return;
            }

            int wordId = currentWord.WordID;
            int masteryLevel = 100;

            var result = await _learningService.SlayWordAsync(userId, wordId, masteryLevel);
            if (result.Success)
            {
                PlaySound("Slash");
                ShowSnackbar($"斩杀成功");
                SkipWord();
            }
            else
            {
                ShowSnackbar($"斩杀失败: {result.Message}");
            }
        }

        private async void SkipWord_Click(object sender, RoutedEventArgs e)
        {
            SkipWord();
        }

        private void Switch_Click(object sender, RoutedEventArgs e)
        {
            PlaySound("Switch");
        }


        public class LeaderboardItem
        {
            public int Rank { get; set; }
            public string OriginalUsername { get; set; } // 存储原始用户名
            public int Score { get; set; }
            public bool IsMe { get; set; }

            // 处理用户名显示逻辑：前三位 + ***
            public string DisplayUsername
            {
                get
                {
                    if (string.IsNullOrEmpty(OriginalUsername)) return "***";
                    if (IsMe) return OriginalUsername; // 自己的名字通常显示全名，或者你也想脱敏可以去掉这行

                    if (OriginalUsername.Length <= 3)
                    {
                        return OriginalUsername;
                    }
                    else
                    {
                        return OriginalUsername.Substring(0, 3) + "***";
                    }
                }
            }

            public string RankColor
            {
                get
                {
                    switch (Rank)
                    {
                        case 1: return "#FFD700";
                        case 2: return "#C0C0C0";
                        case 3: return "#CD7F32";
                        default: return "#666666";
                    }
                }
            }

            public string Background => IsMe ? "#E3F2FD" : "Transparent"; // 只有自己有背景色，其他人透明
            public string FontWeight => IsMe ? "Bold" : "Normal";
        }

        private async void LoadLeaderboardData()
        {
            try
            {
                RankLoadingProgressBar.Visibility = Visibility.Visible;
                RankingListBox.Visibility = Visibility.Collapsed;

                string searchText = RankSearchBox.Text.Trim();

                // 调用新的后端接口
                // 注意：这里你需要去 MegaWordService.cs (客户端代理类) 添加 GetLeaderboardPaged 方法
                // 或者重新更新服务引用。假设客户端代理已更新：
                var result = await _webService.GetLeaderboardPaged(_rankPageIndex, _rankPageSize, searchText);

                if (result.Success)
                {
                    _rankTotalCount = result.TotalCount;
                    var uiList = new List<LeaderboardItem>();

                    foreach (var item in result.Data)
                    {
                        uiList.Add(new LeaderboardItem
                        {
                            Rank = item.Rank,
                            OriginalUsername = item.Username,
                            Score = item.Score,
                            IsMe = (_userConfig != null && item.UserId == _userConfig.UserID)
                        });
                    }

                    RankingListBox.ItemsSource = uiList;

                    // 更新分页文字 "1 / 5"
                    int totalPages = (int)Math.Ceiling((double)_rankTotalCount / _rankPageSize);
                    if (totalPages == 0) totalPages = 1;
                    RankPageText.Text = $"{_rankPageIndex} / {totalPages}";

                    // 控制按钮状态
                    PrevPageButton.IsEnabled = _rankPageIndex > 1;
                    NextPageButton.IsEnabled = _rankPageIndex < totalPages;
                }
                else
                {
                    ShowSnackbar(result.Message);
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar("加载排行榜失败: " + ex.Message);
            }
            finally
            {
                RankLoadingProgressBar.Visibility = Visibility.Collapsed;
                RankingListBox.Visibility = Visibility.Visible;
            }
        }

        private void ShowRank_Click(object sender, RoutedEventArgs e)
        {
            _rankPageIndex = 1; // 重置为第一页
            RankSearchBox.Text = ""; // 清空搜索框
            LoadLeaderboardData();
            NavigateTo("RankingPage");
        }

        private void RankSearchButton_Click(object sender, RoutedEventArgs e)
        {
            _rankPageIndex = 1; // 搜索时重置为第一页
            LoadLeaderboardData();
        }

        private void RankPrevPage_Click(object sender, RoutedEventArgs e)
        {
            if (_rankPageIndex > 1)
            {
                _rankPageIndex--;
                LoadLeaderboardData();
            }
        }

        private void RankNextPage_Click(object sender, RoutedEventArgs e)
        {
            int totalPages = (int)Math.Ceiling((double)_rankTotalCount / _rankPageSize);
            if (_rankPageIndex < totalPages)
            {
                _rankPageIndex++;
                LoadLeaderboardData();
            }
        }

        // 支持回车搜索
        private void RankSearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                RankSearchButton_Click(sender, e);
            }
        }

        private async void SubscribeButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int userId = _userConfig.UserID;  // 当前用户ID
                if (sender is Button button && button.DataContext is WordBook wordBook)
                {
                    int bookId = wordBook.BookID;

                    // 调用服务器方法
                    var result = await _webService.SubscribeOrUnsubscribe(userId, bookId);

                    // 更新按钮状态
                    if (sender is Button btn)
                    {
                        btn.IsEnabled = true;

                        if (result.Success)
                        {
                            await _learningService.ResetForNextDayAsync();
                            await _learningService.InitializeLearningStateAsync(_userConfig.UserID);
                            var stats = await _learningService.GetDailyStatsAsync(_userConfig.UserID);
                            UpdateMainPage(stats);
                            // 根据订阅状态更新按钮文本
                            btn.Content = result.IsSubscribed ? "已订阅" : "订阅";

                            // 根据订阅状态设置按钮样式
                            if (result.IsSubscribed)
                            {
                                // 已订阅状态 - 使用Outlined样式
                                btn.Style = (Style)FindResource("MaterialDesignOutlinedButton");
                            }
                            else
                            {
                                // 未订阅状态 - 使用Raised样式
                                btn.Style = (Style)FindResource("MaterialDesignRaisedButton");
                            }

                            ShowSnackbar($"{result.Action}成功");
                        }
                        else
                        {
                            btn.Content = "订阅"; // 失败时恢复默认文本
                            ShowSnackbar($"{result.Action}失败");
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                // 恢复按钮状态
                if (sender is Button button)
                {
                    button.IsEnabled = true;
                    button.Content = "订阅";
                }
                ShowSnackbar($"操作失败: {ex.Message}");
            }
        }

        private async void SaveWordBookButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int currentUserId = _userConfig.UserID;
                string bookName = MyBookName.Text?.Trim();
                string description = MyBookdesc.Text?.Trim();
                bool isPublic = MyBookIsPublic.IsChecked ?? false;

                // 输入验证
                if (string.IsNullOrWhiteSpace(bookName))
                {
                    ShowSnackbar("请输入词库名称");
                    MyBookName.Focus();
                    return;
                }

                if (sender is Button button)
                {
                    button.IsEnabled = false;
                    string originalText = button.Content.ToString();
                    button.Content = "保存中...";

                    try
                    {
                        // 1. 获取所有词库（包括自己的）
                        var wordBooksResult = await _webService.GetWordBooks(null, false);

                        if (!wordBooksResult.Success)
                        {
                            ShowSnackbar("获取词库信息失败: " + wordBooksResult.Message);
                            return;
                        }

                        WordBookOperationResult result;
                        bool isUpdate = false;
                        int bookId = 0;

                        // 2. 从所有词库中查找当前用户创建的词库
                        var myWordBook = wordBooksResult.WordBooks?.FirstOrDefault(wb => wb.CreatedBy == currentUserId);

                        if (myWordBook != null)
                        {
                            // 用户已有词库，进行更新
                            bookId = myWordBook.BookID;
                            isUpdate = true;

                            Console.WriteLine($"找到用户词库: ID={bookId}, 名称={myWordBook.BookName}");

                            result = await _webService.UpdateWordBook(bookId, bookName, description, isPublic, currentUserId);
                            Console.WriteLine($"更新结果: Success={result.Success}, Message={result.Message}");
                        }
                        else
                        {
                            // 用户没有词库，创建新词库
                            Console.WriteLine("用户没有词库，创建新词库");
                            result = await _webService.AddWordBook(bookName, description, isPublic, currentUserId);
                            Console.WriteLine($"创建结果: Success={result.Success}, Message={result.Message}, BookID={result.BookID}");
                            if (result.Success && result.BookID > 0)
                            {
                                var subscribeResult = await _webService.SubscribeOrUnsubscribe(currentUserId, result.BookID);
                                if (subscribeResult.Success)
                                {
                                    Console.WriteLine($"自动订阅成功: BookID={result.BookID}");
                                    ShowSnackbar("词库创建成功，已自动订阅");
                                }
                                else
                                {
                                    Console.WriteLine($"自动订阅失败: {subscribeResult.Message}");
                                    ShowSnackbar("词库创建成功，但自动订阅失败，请手动订阅");
                                }
                            }
                        }

                        button.IsEnabled = true;

                        if (result.Success)
                        {
                            string action = isUpdate ? "更新" : "创建";
                            ShowSnackbar($"保存成功");

                            // 更新按钮文本
                            button.Content = "保存";
                        }
                        else
                        {
                            button.Content = originalText;
                            ShowSnackbar(result.Message ?? "操作失败");
                        }
                    }
                    catch (Exception ex)
                    {
                        button.IsEnabled = true;
                        button.Content = originalText;
                        ShowSnackbar($"操作异常: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                if (sender is Button button)
                {
                    button.IsEnabled = true;
                    button.Content = "保存";
                }
                ShowSnackbar($"系统错误: {ex.Message}");
            }
        }


        private void SourceLangComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        { // 添加null检查
            if (SourceLangComboBox == null || TargetLangComboBox == null)
                return;

            if (SourceLangComboBox.SelectedIndex == TargetLangComboBox.SelectedIndex)
            {
                // 防止循环触发
                TargetLangComboBox.SelectionChanged -= TargetLangComboBox_SelectionChanged;
                TargetLangComboBox.SelectedIndex = 1 - SourceLangComboBox.SelectedIndex;
                TargetLangComboBox.SelectionChanged += TargetLangComboBox_SelectionChanged;
            }
        }

        private void TargetLangComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SourceLangComboBox == null || TargetLangComboBox == null)
                return;

            if (SourceLangComboBox.SelectedIndex == TargetLangComboBox.SelectedIndex)
            {
                SourceLangComboBox.SelectionChanged -= SourceLangComboBox_SelectionChanged;
                SourceLangComboBox.SelectedIndex = 1 - TargetLangComboBox.SelectedIndex;
                SourceLangComboBox.SelectionChanged += SourceLangComboBox_SelectionChanged;
            }
        }

        
        private void SwapLanguages_Click(object sender, RoutedEventArgs e)
        {
            if (SourceLangComboBox == null || TargetLangComboBox == null)
                return;

           
            int sourceIndex = SourceLangComboBox.SelectedIndex;
            int targetIndex = TargetLangComboBox.SelectedIndex;

            
            SourceLangComboBox.SelectedIndex = targetIndex;
            TargetLangComboBox.SelectedIndex = sourceIndex;

            
            string tempText = SourceTextBox.Text;
            SourceTextBox.Text = ResultTextBox.Text;
            ResultTextBox.Text = tempText;
        }


        private async void TranslateButton_Click(object sender, RoutedEventArgs e)
        {
            var translator = new YoudaoZhiyunService();

            string inputText = SourceTextBox.Text.Trim();

            if (string.IsNullOrEmpty(inputText))
            {
                ResultTextBox.Text = "";
                return;
            }

            try
            {
                ResultTextBox.Text = "翻译中...";

                // 根据语言选择调用对应方法
                string result;
                if (SourceLangComboBox.SelectedIndex == 0) // 中文→英文
                {
                    result = await translator.ChineseToEnglish(inputText);
                }
                else // 英文→中文
                {
                    result = await translator.EnglishToChinese(inputText);
                }

                ResultTextBox.Text = result;
            }
            catch (Exception ex)
            {
                ResultTextBox.Text = $"翻译失败: {ex.Message}";
            }
        }
        private void CopyResultButton_Click(object sender, RoutedEventArgs e)
        {
            string text = ResultTextBox.Text;
            CopyToClipboard(text);
        }

        private void ImportWord_Click(object sender, RoutedEventArgs e)
        {
            if(_currentWord != null)
            {
                SourceTextBox.Text = _currentWord;
                string msg = "导入单词：" + _currentWord;
                ShowSnackbar(msg);
            }
            else
            {
                ShowSnackbar("单词不存在");
            }
        }

        private void SwitchAutoPlaySound_Click(object sender, RoutedEventArgs e)
        {
            PlaySound("Switch");
            ChangeSettingAutoPlaySound();
            ApplyCurrentSettings();
        }

        private void SwtchSoundEffects_Click(object sender, RoutedEventArgs e)
        {
            PlaySound("Switch");
            ChangeSettingEnableSoundEffects();
            ApplyCurrentSettings();
        }

        private void SwtchTranslation_Click(object sender, RoutedEventArgs e)
        {
            PlaySound("Switch");
            ChangeSettingEnableTranslation();
            ApplyCurrentSettings();
        }




        private void SwtchRanking_Click(object sender, RoutedEventArgs e)
        {
            PlaySound("Switch");
            ChangeSettingShowScoreRanking();
            ApplyCurrentSettings();
        }

        private async void Search_Text_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await LoadWordDataAsync(_currentBookId, _currentEditAble, Search_Text.Text);
            }
        }

        private async void CopyWord_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is WordItem wordItem)
                {
                    CopyToClipboard($"{wordItem.English} - {wordItem.Chinese}");
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar($"复制失败：{ex.Message}");
            }
        }

        private async void SaveGoalsButton_Click(object sender,RoutedEventArgs e)
        {
            int.TryParse(DailyGoalTextBox.Text, out int dailyGoal);
            int.TryParse(ReviewGoalTextBox.Text, out int dailyReviewGoal);
            _dailyStudyGoal = dailyGoal;
            _dailyReviewGoal = dailyReviewGoal;
            await ShowLoadingDialogAsync(
                () => SetUserStudyGoalsAsync(_dailyStudyGoal, _dailyReviewGoal),
                "正在加载数据...", true, true, true);
        }


        private async void SearchWordsButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadWordDataAsync(_currentBookId,_currentEditAble, Search_Text.Text);
        }


        private void AddWordButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 获取当前列表中的最大索引
                int maxIndex = _wordItems.Count > 0 ? _wordItems.Max(item => item.Index) : 0;

                // 创建新的空单词项
                var newWordItem = new WordItem
                {
                    Index = maxIndex + 1,
                    English = "",
                    Chinese = "",
                    WordID = 0
                };

                // 添加到列表（不清除现有数据）
                _wordItems.Add(newWordItem);

                // 刷新界面显示
                if (WordsItemsControlE.ItemsSource == _wordItems)
                {
                    WordsItemsControlE.ItemsSource = null;
                    WordsItemsControlE.ItemsSource = _wordItems;
                }
                else
                {
                    WordsItemsControlE.ItemsSource = _wordItems;
                }

                ShowSnackbar("已添加新单词行，请填写内容");
            }
            catch (Exception ex)
            {
                ShowSnackbar($"添加单词失败: {ex.Message}");
            }
        }

        private async void EditWordButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is FrameworkElement element && element.DataContext is WordItem wordItem)
                {
                    int bookId = _currentBookId; // 当前词库ID
                    int wordId = wordItem.WordID; // 单词ID（0表示新创建）
                    string english = wordItem.English?.Trim();
                    string chinese = wordItem.Chinese?.Trim();

                    // 验证输入
                    if (string.IsNullOrWhiteSpace(english))
                    {
                        ShowSnackbar("请输入英文单词");
                        return;
                    }

                    if (string.IsNullOrWhiteSpace(chinese))
                    {
                        ShowSnackbar("请输入中文释义");
                        return;
                    }

                    // 显示加载状态
                    if (element is Button button)
                    {
                        button.IsEnabled = false;
                        string originalText = button.Content.ToString();
                        button.Content = "保存中...";

                        try
                        {
                            OperationResult result;

                            if (wordId == 0)
                            {
                                // 创建新单词
                                result = await _webService.CreateWord(bookId, english, chinese);
                            }
                            else
                            {
                                // 更新现有单词
                                result = await _webService.UpdateWord(wordId, english, chinese);
                            }

                            button.IsEnabled = true;
                            button.Content = originalText;

                            await _learningService.ResetForNextDayAsync();
                            await _learningService.InitializeLearningStateAsync(_userConfig.UserID);
                            var stats = await _learningService.GetDailyStatsAsync(_userConfig.UserID);
                            UpdateMainPage(stats);
                            if (result.Success)
                            {
                                string action = wordId == 0 ? "创建" : "更新";
                                ShowSnackbar($"{action}单词成功");


                                
                            }
                            else
                            {
                                ShowSnackbar(result.Message ?? "操作失败");
                            }
                        }
                        catch (Exception ex)
                        {
                            button.IsEnabled = true;
                            button.Content = "保存";
                            ShowSnackbar($"操作异常: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar($"保存失败: {ex.Message}");
            }
        }


        private async void DeleteWordButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is FrameworkElement element && element.DataContext is WordItem wordItem)
                {
                    int wordId = wordItem.WordID;

                    // 如果WordID为0，直接删除本地项（用户添加的假项目）
                    if (wordId == 0)
                    {
                        _wordItems.Remove(wordItem);
                        ShowSnackbar("单词已删除");
                        return;
                    }

                    // 使用自定义确认对话框
                    var confirmResult = await ShowConfirmationOptionsAsync(
                        operation: async () => await DeleteWordFromServer(wordId, wordItem),
                        questionText: "确定要删除这个单词吗？",
                        confirmText: "删除",
                        cancelText: "取消"
                    );

                    // 如果用户取消或关闭对话框，直接返回
                    if (confirmResult != true)
                    {
                        await _learningService.ResetForNextDayAsync();
                        await _learningService.InitializeLearningStateAsync(_userConfig.UserID);
                        var stats = await _learningService.GetDailyStatsAsync(_userConfig.UserID);
                        UpdateMainPage(stats);
                        return; 
                    }
                }
            }
            catch (Exception ex)
            {
                ShowSnackbar($"删除失败: {ex.Message}");
            }
        }

        // 实际的删除操作方法
        private async Task<OperationResult> DeleteWordFromServer(int wordId, WordItem wordItem)
        {
            try
            {
                // 调用服务器删除方法
                var deleteResult = await _webService.DeleteWord(wordId);

                if (deleteResult.Success)
                {
                    // 从列表中移除
                    _wordItems.Remove(wordItem);
                    return new OperationResult { Success = true, Message = "单词删除成功" };
                }
                else
                {
                    return new OperationResult { Success = false, Message = deleteResult.Message ?? "删除失败" };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = $"删除异常: {ex.Message}" };
            }
        }


        private async void Debug_Click(object sender, RoutedEventArgs e)
        {
            string connectionString = "Server=localhost;Database=MegaWord_Slash;Integrated Security=True;";
            string jsonFilePath = "C:/Json.json";
            int bookId = 1; // 词库ID



            // 方法2：批量插入（推荐大数据量）
            var bulkImporter = new BulkJsonImporter(connectionString);
            await bulkImporter.BulkImportWords(jsonFilePath, bookId);
        }


        private void TextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null)
            {
                // 清除提示文本
                if (textBox.Text == "点击编辑词库名称" || textBox.Text == "点击编辑词库介绍...")
                {
                    textBox.Text = "";
                    textBox.FontStyle = FontStyles.Normal;
                    textBox.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#333333"));
                }
            }
        }

        /// <summary>
        /// 加载词库
        /// </summary>
        public ObservableCollection<WordBook> WordBooks { get; set; } = new ObservableCollection<WordBook>();

        private async Task<OperationResult> LoadWordBooksAsync()
        {
            try
            {
                // 获取当前用户ID
                int currentUserId = _userConfig.UserID;

                // 调用服务器WebService方法获取词库列表
                var result = await _webService.GetWordBooks(currentUserId, isPublicOnly: false);

                // 检查是否成功
                if (!result.Success)
                {
                    ShowSnackbar($"加载失败: {result.Message}");
                    return new OperationResult
                    {
                        Success = false,
                        Message = result.Message
                    };
                }

                // 新增：获取用户自己的词库信息
                var allBooksResult = await _webService.GetWordBooks(null, false);
                if (allBooksResult.Success && allBooksResult.WordBooks != null)
                {
                    var myWordBook = allBooksResult.WordBooks.FirstOrDefault(wb => wb.CreatedBy == currentUserId);
                    if (myWordBook != null)
                    {
                        // 保存到属性中供其他方法使用
                        MyBookName.Text = myWordBook.BookName;
                        MyBookdesc.Text = myWordBook.Description;
                        MyBookIsPublic.IsChecked = myWordBook.IsPublic;
                    }
                }

                // 清空现有数据
                WordBooks.Clear();

                // 转换并添加数据
                foreach (var book in result.WordBooks)
                {
                    WordBooks.Add(new WordBook
                    {
                        BookID = book.BookID,
                        BookName = book.BookName,
                        Description = book.Description,
                        IsPublic = book.IsPublic,
                        CreatedBy = book.CreatedByName,  // 使用用户名
                        CreatedAt = book.CreatedAt,
                        IsSubscribed = book.IsActive     // 使用订阅状态
                    });
                }

                // 绑定到界面
                PublicBooksList.ItemsSource = WordBooks;

                return new OperationResult
                {
                    Success = true,
                    Message = $"成功加载 {result.Count} 个词库"
                };
            }
            catch (Exception ex)
            {
                ShowSnackbar($"加载词库失败: {ex.Message}");
                return new OperationResult
                {
                    Success = false,
                    Message = $"加载词库时出错: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 调用示例 双层弹窗
        /// </summary>
        /*
        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            bool? result = await ShowConfirmationOptionsAsync(
               async () =>
               {
                   // 在确认弹窗内调用ShowLoadingDialogAsync
                   var loadingResult = await ShowLoadingDialogAsync(
                       () => SetUserStudyGoalsAsync(_dailyStudyGoal, _dailyReviewGoal),
                       "正在保存学习目标...",
                       true, true, true
                   );
                   return loadingResult;
               },
               "确定要保存学习目标吗？",
               "确认保存",
               "取消"
              );

           if (result == true)
           {
                ShowSnackbar("用户确认并执行了操作");
           }
            else if (result == false)
            {
                ShowSnackbar("用户取消了操作");
            }
            else
            {
                ShowSnackbar("对话框被关闭");
            }
        }*/

        /// <summary>
        /// 测试按钮点击事件
        /// </summary>


        private async Task<OperationResult> LoadWordDataAsync(int bookId, bool editAble,string searchText = null)
        {
            try
            {
                // 调用服务器方法获取词库单词
                var result = await _webService.SearchWords(bookId, searchText);

                if (result.Success)
                {
                    // 清空现有数据
                    _wordItems.Clear();

                    // 转换服务器返回的数据
                    int index = 1;
                    foreach (var word in result.Words)
                    {
                        _wordItems.Add(new WordItem
                        {
                            Index = index++,
                            WordID = word.WordID,
                            English = word.English,
                            Chinese = word.Chinese,
                        });
                    }

                    // 绑定到界面
                    if(editAble==false)
                        WordsItemsControl.ItemsSource = _wordItems;
                    else
                        WordsItemsControlE.ItemsSource = _wordItems;

                    return new OperationResult
                        {
                            Success = true,
                            Message = $"成功加载 {_wordItems.Count} 个单词"
                        };
                }
                else
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = result.Message ?? "加载单词失败"
                    };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"加载单词数据时出错: {ex.Message}"
                };
            }
        }









        private void EditableTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (textBox != null)
            {
                // 选中所有文本方便编辑
                textBox.SelectAll();
            }
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            await _learningService.InitializeAsync(_userConfig.UserID);
            var a =await _learningService.LoadStateAsync();
            a.ActualReviewCount = 99;

            await _learningService.SaveStateAsync(a);
        }
    }


    public class WordBook : INotifyPropertyChanged
    {
        public int BookID { get; set; }
        public string BookName { get; set; }
        public string Description { get; set; }
        public bool IsPublic { get; set; } = true;
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsSubscribed
        {
            get => _isSubscribed;
            set
            {
                if (_isSubscribed != value)
                {
                    _isSubscribed = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SubscribeButtonText));
                    OnPropertyChanged(nameof(SubscribeButtonStyle)); // 修正拼写错误
                }
            }
        }
        private bool _isSubscribed;
        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
        public string SubscribeButtonText
        {
            get => IsSubscribed ? "已订阅" : "订阅";
        }
        public Style SubscribeButtonStyle
        {
            get
            {
                return IsSubscribed
                    ? (Style)Application.Current.FindResource("MaterialDesignOutlinedButton")
                    : (Style)Application.Current.FindResource("MaterialDesignRaisedButton");
            }
        }
    }

}
