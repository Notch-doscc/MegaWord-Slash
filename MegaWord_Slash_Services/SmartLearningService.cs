using MegaWord_Slash.Server;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Web.Services;

namespace MegaWord_Slash_Services
{
    public class SmartLearningService
    {
        private readonly MegaWordService _megaWordService;
        private List<ClientWord> _reviewWords = new List<ClientWord>();
        private List<ClientWord> _studyWords = new List<ClientWord>();
        private Random _random = new Random();

        // 状态管理
        private const string StateFileName = "MegaWordSlash/learning_state.json";
        private LearningState _currentState;

        public SmartLearningService()
        {
            _megaWordService = new MegaWordService();
        }

        #region 状态管理
        public class LearningState
        {
            public DateTime LastStudyDate { get; set; }
            public DateTime LastReviewDate { get; set; }
            public int StudyProgress { get; set; }
            public int ReviewProgress { get; set; }
            public int StudyGoal { get; set; } = 0;
            public int ReviewGoal { get; set; } = 0;


            public int ActualStudyCount { get; set; }
            public int ActualReviewCount { get; set; }

            public bool NeedReviewToday => LastReviewDate.Date < DateTime.Today;
            public bool NeedStudyToday => LastStudyDate.Date < DateTime.Today;
            public bool ReviewCompleted => ReviewProgress >= ActualReviewCount && LastReviewDate.Date == DateTime.Today;
            public bool StudyCompleted => StudyProgress >= ActualStudyCount && LastStudyDate.Date == DateTime.Today;
            public bool TodayCompleted => ReviewCompleted && StudyCompleted;

            public LearningState()
            {
                LastStudyDate = DateTime.MinValue;
                LastReviewDate = DateTime.MinValue;

                ActualStudyCount = StudyGoal;
                ActualReviewCount = ReviewGoal;
            }

        }

        public class DailyStats
        {
            public int StudyProgress { get; set; }
            public int StudyGoal { get; set; }
            public int ActualStudyCount { get; set; }
            public int ReviewProgress { get; set; }
            public int ReviewGoal { get; set; }
            public int ActualReviewCount { get; set; }
            public bool StudyCompleted { get; set; }
            public bool ReviewCompleted { get; set; }
            public bool TodayCompleted { get; set; }
            public int TotalProgress => StudyProgress + ReviewProgress;

            public double ActualCompletionRate => TotalActual == 0 ? 0 : (double)TotalProgress / TotalActual;
            public int TotalGoal => StudyGoal + ReviewGoal;
            public int TotalActual => ActualStudyCount + ActualReviewCount;
            public double CompletionRate => TotalActual == 0 ? 0 : (double)TotalProgress / TotalActual;
        }

        public async Task<LearningState> LoadStateAsync()
        {
            try
            {
                var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), StateFileName);
                if (File.Exists(filePath))
                {
                    var json = File.ReadAllText(filePath);
                    return JsonSerializer.Deserialize<LearningState>(json) ?? new LearningState();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"加载学习状态失败: {ex.Message}");
            }
            return new LearningState();
        }

        public async Task SaveStateAsync(LearningState state)
        {
            try
            {
                var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), StateFileName);
                var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存学习状态失败: {ex.Message}");
            }
        }




        public async Task ResetForNextDayAsync()
        {
            var state = await LoadStateAsync();
            state.StudyProgress = 0;
            state.ReviewProgress = 0;
            state.ActualStudyCount = state.StudyGoal;  // 重置为默认值
            state.ActualReviewCount = state.ReviewGoal; // 重置为默认值
            state.LastStudyDate = DateTime.Today.AddDays(-1);
            state.LastReviewDate = DateTime.Today.AddDays(-1);
            await SaveStateAsync(state);
        }
        /// <summary>
        /// 初始化学习状态（软件启动时调用）
        /// 如果文件不存在则创建，如果存在则更新目标设置
        /// </summary>
        public async Task InitializeLearningStateAsync(int userId)
        {
            try
            {
                // 1. 从服务器获取最新的学习目标
                var goalsResult = await _megaWordService.GetUserStats(userId);
                if (!goalsResult.Success)
                {
                    throw new Exception($"获取学习目标失败: {goalsResult.Message}");
                }

                // 2. 加载或创建学习状态
                LearningState state;
                var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), StateFileName);
                bool fileExists = File.Exists(filePath);

                if (fileExists)
                {
                    // 文件存在：从文件加载，但更新目标设置
                    state = await LoadStateAsync();


                    // 只更新目标设置，保留其他数据
                    state.StudyGoal = goalsResult.DailyGoal;
                    state.ReviewGoal = goalsResult.ReviewGoal;
                    await SaveStateAsync(state);
                    await InitializeAsync(userId);
                }
                else
                {
                    // 文件不存在：创建新的状态对象
                    state = new LearningState
                    {
                        StudyGoal = goalsResult.DailyGoal,
                        ReviewGoal = goalsResult.ReviewGoal,
                        StudyProgress = 0,
                        ReviewProgress = 0,
                        ActualStudyCount = goalsResult.DailyGoal,  // 默认等于目标
                        ActualReviewCount = goalsResult.ReviewGoal, // 默认等于目标
                        LastStudyDate = DateTime.Today.AddDays(-1), // 设置为昨天，表示需要学习
                        LastReviewDate = DateTime.Today.AddDays(-1)
                    };
                }

                // 3. 保存状态
                await SaveStateAsync(state);
            }
            catch (Exception ex)
            {
                throw new Exception($"初始化{userId}学习状态失败: {ex.Message}");
            }
        }



        #endregion

        #region 题目类型和结果
        public enum QuestionType
        {
            EnglishToChinese,
            ChineseToEnglish,
        }

        public class Question
        {
            public QuestionType Type { get; set; }
            public ClientWord Word { get; set; }
            public string QuestionText { get; set; }
            public string CorrectAnswer { get; set; }
            public List<string> Options { get; set; } = new List<string>();
            public bool IsReview { get; set; }
        }

        public class AnswerResult
        {
            public bool IsCorrect { get; set; }
            public string UserAnswer { get; set; }
            public string CorrectAnswer { get; set; }
            public int NewMasteryLevel { get; set; }
            public string Feedback { get; set; }
            public bool IsReview { get; set; }
            public DailyStats Stats { get; set; }
        }
        #endregion

        #region 核心业务方法（修改为使用服务器方法）
        /// <summary>
        /// 初始化学习会话
        /// </summary>
        public async Task InitializeAsync(int userId)
        {
            _currentState = await LoadStateAsync();
            bool needsReset = false;
            // 检查学习部分是否需要重置
            if (_currentState.LastStudyDate.Date < DateTime.Today)
            {
                // 昨天或更早，需要检查是否应该重置
                bool wasCompletedYesterday = _currentState.LastStudyDate.Date == DateTime.Today.AddDays(-1) &&
                             ((_currentState.StudyProgress >= _currentState.ActualStudyCount)&& _currentState.ActualStudyCount!=0);


                if (wasCompletedYesterday)
                {
                    // 昨天已完成 或 昨天获取不到单词 → 需要重置
                    needsReset = true;
                }
            }
            // 检查复习部分是否需要重置
            if (_currentState.LastReviewDate.Date < DateTime.Today)
            {
                bool wasCompletedYesterday = _currentState.LastReviewDate.Date == DateTime.Today.AddDays(-1) &&
                             ((_currentState.ReviewProgress >= _currentState.ActualReviewCount)&& _currentState.ActualReviewCount!=0);
                if (wasCompletedYesterday)
                {
                    needsReset = true;
                }
            }

            if (needsReset)
            {
                await ResetForNextDayAsync();
                _currentState = await LoadStateAsync();
            }


            var newWords = await GetNewWordsFromServerAsync(userId, _currentState.StudyGoal);
            _currentState.ActualStudyCount = newWords?.Count ?? 0;
            var reviewWords = await GetReviewWordsFromServerAsync(userId, _currentState.ReviewGoal);
            _currentState.ActualReviewCount = reviewWords?.Count ?? 0;
            await SaveStateAsync(_currentState);
        }



        /// <summary>
        /// 获取下一个题目
        /// </summary>
        public async Task<(Question Question, bool IsReview)> GetNextQuestionAsync(int userId)
        {
            if (_currentState == null)
                await InitializeAsync(userId);


            // 1. 优先处理复习
            if (_currentState.NeedReviewToday && _currentState.ActualReviewCount > 0 && _currentState.ReviewProgress < _currentState.ActualReviewCount)
            {
                var reviewQuestion = await GetReviewQuestionAsync(userId);
                if (reviewQuestion != null) return (reviewQuestion, true);
            }

            // 2. 再处理学习
            if (_currentState.NeedStudyToday && _currentState.ActualStudyCount > 0 && _currentState.StudyProgress < _currentState.ActualStudyCount)
            {
                var studyQuestion = await GetStudyQuestionAsync(userId);
                if (studyQuestion != null) return (studyQuestion, false);
            }

            return (null, false); // 今日任务完成

        }


        /// <summary>
        /// 跳过单词
        /// </summary>
        public async Task<AnswerResult> SkipCurrentWordAsync(int userId, bool isReview)
        {
            var currentWord = GetCurrentWord(isReview);
            if (currentWord == null)
                throw new InvalidOperationException("没有当前单词");


            // 只更新进度，不更新 LastReviewDate/LastStudyDate
            if (isReview)
            {
                // 只更新复习进度
                if (_currentState.ReviewProgress < _currentState.ActualReviewCount)
                {
                    _currentState.ReviewProgress++;
                }
            }
            else
            {
                // 只更新学习进度
                if (_currentState.StudyProgress < _currentState.ActualStudyCount)
                {
                    _currentState.StudyProgress++;
                }
            }

            await SaveStateAsync(_currentState);

            return new AnswerResult
            {
                IsCorrect = false,
                UserAnswer = null,
                CorrectAnswer = GetCorrectAnswer(currentWord, isReview),
                NewMasteryLevel = 0,
                IsReview = isReview,
                Feedback = $"已跳过: {currentWord.English}", // 跳过提示
                Stats = await GetDailyStatsAsync(userId)
            };
        }

        /// <summary>
        /// 提交答案
        /// </summary>
        public async Task<AnswerResult> SubmitAnswerAsync(int userId, string userAnswer, bool isCorrect, bool isReview)
        {
            var currentWord = GetCurrentWord(isReview);
            if (currentWord == null)
                throw new InvalidOperationException("没有当前单词");

            // 使用服务器方法更新掌握度
            int newMastery = await _megaWordService.ProcessAnswerAsync(userId, currentWord.WordID, isCorrect);

            // 更新进度
            if (isReview)
            {
                // 更新复习进度
                if (_currentState.ReviewProgress < _currentState.ActualReviewCount)
                {
                    _currentState.ReviewProgress++;
                    if (_currentState.ReviewProgress >= _currentState.ActualReviewCount)
                    {
                        _currentState.LastReviewDate = DateTime.Today;
                    }
                }
            }
            else
            {
                // 更新学习进度
                if (_currentState.StudyProgress < _currentState.ActualStudyCount)
                {
                    _currentState.StudyProgress++;
                    if (_currentState.StudyProgress >= _currentState.ActualStudyCount)
                    {
                        _currentState.LastStudyDate = DateTime.Today;
                    }
                }
            }


            await SaveStateAsync(_currentState);

            return new AnswerResult
            {
                IsCorrect = isCorrect,
                UserAnswer = userAnswer,
                CorrectAnswer = GetCorrectAnswer(currentWord, isReview),
                NewMasteryLevel = newMastery,
                IsReview = isReview,
                Feedback = isCorrect ? "回答正确！" : $"正确答案：{GetCorrectAnswer(currentWord, isReview)}",
                Stats = await GetDailyStatsAsync(userId)
            };
        }

        /// <summary>
        /// 获取今日统计
        /// </summary>
        public async Task<DailyStats> GetDailyStatsAsync(int userId)
        {
            if (_currentState == null)
                await InitializeAsync(userId);

            return new DailyStats
            {
                StudyProgress = _currentState.StudyProgress,
                StudyGoal = _currentState.StudyGoal,
                ActualStudyCount = _currentState.ActualStudyCount,
                ReviewProgress = _currentState.ReviewProgress,
                ReviewGoal = _currentState.ReviewGoal,
                ActualReviewCount = _currentState.ActualReviewCount,
                StudyCompleted = _currentState.StudyCompleted,
                ReviewCompleted = _currentState.ReviewCompleted,
                TodayCompleted = _currentState.TodayCompleted
            };
        }


        /// <summary>
        /// 重置实际单词数量（只操作 ActualStudyCount 和 ActualReviewCount）
        /// </summary>
        public async Task ResetActualWordCountsAsync(int userId)
        {
            try
            {

                // 1. 确保状态已加载
                if (_currentState == null)
                {
                    _currentState = await LoadStateAsync();
                }

                // 2. 从服务器获取实际单词数量
                var newWords = await GetNewWordsFromServerAsync(userId, _currentState.StudyGoal);
                var reviewWords = await GetReviewWordsFromServerAsync(userId, _currentState.ReviewGoal);

                int actualStudyCount = newWords?.Count ?? 0;
                int actualReviewCount = reviewWords?.Count ?? 0;


                // 3. 只重置这两个属性
                _currentState.ActualStudyCount = actualStudyCount;
                _currentState.ActualReviewCount = actualReviewCount;

                // 4. 保存状态
                await SaveStateAsync(_currentState);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"重置实际单词数量失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 重新获取新的学习单词（再获取单词功能）
        /// </summary>
        public async Task<bool> ResetForNewSessionAsync(int userId)
        {
            try
            {
                // 1. 加载当前状态
                var state = await LoadStateAsync();
                if (state == null)
                {
                    await InitializeLearningStateAsync(userId);
                    return true;
                }

                // 2. 检查是否是今天的学习
                if (state.LastStudyDate.Date == DateTime.Today)
                {
                    // 3. 重置学习进度（但不重置复习进度）
                    state.StudyProgress = 0;
                    state.LastStudyDate = DateTime.Today; // 保持今天日期

                    // 4. 清空当前的学习单词列表，强制重新获取
                    _studyWords.Clear();

                    // 5. 重新获取学习单词（这将触发 GetStudyQuestionAsync 中的重新加载逻辑）
                    var newWords = await GetNewWordsFromServerAsync(userId, state.StudyGoal);
                    if (newWords.Count > 0)
                    {
                        // 随机打乱单词顺序，实现"不同单词"的效果
                        _studyWords = newWords.OrderBy(x => Guid.NewGuid()).ToList();
                        state.ActualStudyCount = _studyWords.Count;
                    }
                    else
                    {
                        // 如果没有新单词可用
                        state.ActualStudyCount = 0;
                    }

                    // 6. 保存状态
                    await SaveStateAsync(state);
                    _currentState = state;

                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ResetForNewSessionAsync error: {ex.Message}");
                return false;
            }
        }


        public async Task<OperationResult> SlayWordAsync(int userId, int wordId, int masteryLevel = 100)
        {
            try
            {
                var result = await _megaWordService.SlayWordAsync(userId, wordId, masteryLevel);

                return result;
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"斩杀单词失败: {ex.Message}"
                };
            }
        }

        public async Task<bool> ResetForReviewSessionAsync(int userId)
        {
            try
            {
                // 1. 加载当前状态
                var state = await LoadStateAsync();
                if (state == null)
                {
                    await InitializeLearningStateAsync(userId);
                    return true;
                }

                // 2. 检查是否是今天的复习
                if (state.LastReviewDate.Date == DateTime.Today)
                {
                    // 3. 重置复习进度（但不重置学习进度）
                    state.ReviewProgress = 0;
                    state.LastReviewDate = DateTime.Today; // 保持今天日期

                    // 4. 清空当前的复习单词列表，强制重新获取
                    _reviewWords.Clear();

                    // 5. 重新获取复习单词
                    var reviewWords = await GetReviewWordsFromServerAsync(userId, state.ReviewGoal);
                    if (reviewWords.Count > 0)
                    {
                        // 随机打乱复习单词顺序
                        _reviewWords = reviewWords.OrderBy(x => Guid.NewGuid()).ToList();
                        //state.ActualReviewCount = _reviewWords.Count;
                    }
                    else
                    {
                        // 如果没有复习单词可用
                        state.ActualReviewCount = 0;
                    }

                    // 6. 保存状态
                    await SaveStateAsync(state);
                    _currentState = state;

                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ResetForReviewSessionAsync error: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region 私有方法（使用服务器方法）
        private async Task<Question> GetReviewQuestionAsync(int userId)
        {
            if (_reviewWords.Count == 0)
            {
                // 使用服务器方法获取复习单词
                _reviewWords = await GetReviewWordsFromServerAsync(userId, _currentState.ReviewGoal);

                if (_reviewWords.Count == 0)
                {
                    if (_currentState.LastReviewDate.Date < DateTime.Today)
                    {
                        _currentState.ActualReviewCount = 0;
                        _currentState.ReviewProgress = 0;
                        _currentState.LastReviewDate = DateTime.Today;
                    }
                    await SaveStateAsync(_currentState);
                    return null;
                }
                //_currentState.ActualReviewCount = _reviewWords.Count;
                await SaveStateAsync(_currentState);
            }

            if (_currentState.ActualReviewCount > 0 && _currentState.ReviewProgress >= _currentState.ActualReviewCount)
            {
                _currentState.LastReviewDate = DateTime.Today;
                await SaveStateAsync(_currentState);
                return null;
            }

            var currentWord = _reviewWords[_currentState.ReviewProgress];
            return await GenerateQuestionWithRandomOptionsAsync(userId, currentWord, isReview: true);
        }

        private async Task<Question> GetStudyQuestionAsync(int userId)
        {
            if (_studyWords.Count == 0)
            {
                // 使用服务器方法获取新单词
                _studyWords = await GetNewWordsFromServerAsync(userId, _currentState.StudyGoal);

                if (_studyWords.Count == 0)
                {
                    if (_currentState.LastStudyDate.Date < DateTime.Today)
                    {
                        _currentState.ActualStudyCount = 0;
                        _currentState.StudyProgress = 0;
                        _currentState.LastStudyDate = DateTime.Today;
                    }

                    await SaveStateAsync(_currentState);
                    return null;
                }
                _currentState.ActualStudyCount = _studyWords.Count;
                await SaveStateAsync(_currentState);
            }

            if (_currentState.StudyProgress >= _currentState.ActualStudyCount)
            {
                _currentState.LastStudyDate = DateTime.Today;
                await SaveStateAsync(_currentState);
                return null;
            }

            var currentWord = _studyWords[_currentState.StudyProgress];
            return await GenerateQuestionWithRandomOptionsAsync(userId, currentWord, isReview: false);
        }

        /// <summary>
        /// 从服务器获取复习单词
        /// </summary>
        private async Task<List<ClientWord>> GetReviewWordsFromServerAsync(int userId, int count)
        {
            try
            {
                var startTime = DateTime.Now;

                var reviewWords = await _megaWordService.GetReviewWords(userId, count);

                var duration = (DateTime.Now - startTime).TotalMilliseconds;

                return reviewWords ?? new List<ClientWord>();
            }
            catch
            {
                return new List<ClientWord>();
            }
        }

        /// <summary>
        /// 从服务器获取新单词
        /// </summary>
        private async Task<List<ClientWord>> GetNewWordsFromServerAsync(int userId, int count)
        {
            try
            {
                // 使用服务器方法
                var newWords = await _megaWordService.GetNewWords(userId, count);
                return newWords;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"从服务器获取新单词失败: {ex.Message}");
                return new List<ClientWord>();
            }
        }

        public ClientWord GetCurrentWord(bool isReview)
        {
            if (isReview)
            {
                if (_currentState.ReviewProgress < _currentState.ActualReviewCount && _currentState.ReviewProgress < _reviewWords.Count)
                {
                    return _reviewWords[_currentState.ReviewProgress];
                }
            }
            else
            {
                if (_currentState.StudyProgress < _currentState.ActualStudyCount && _currentState.StudyProgress < _studyWords.Count)
                {
                    return _studyWords[_currentState.StudyProgress];
                }
            }
            return null;
        }
        #endregion

        #region 随机选项功能
        /// <summary>
        /// 生成带随机选项的题目
        /// </summary>
        private async Task<Question> GenerateQuestionWithRandomOptionsAsync(int userId, ClientWord word, bool isReview)
        {

            var questionType = isReview ? QuestionType.ChineseToEnglish : QuestionType.EnglishToChinese;
            string correctAnswer = questionType == QuestionType.EnglishToChinese ? word.Chinese : word.English;

            // 生成随机选项
            var options = await GenerateRandomOptionsAsync(userId, word.DictionaryID, correctAnswer, word, questionType);

            return new Question
            {
                Type = questionType,
                Word = word,
                IsReview = isReview,
                QuestionText = questionType == QuestionType.EnglishToChinese
                    ? $"“{word.English}” 的意思是？"
                    : $"“{word.Chinese}” 的英文是？",
                CorrectAnswer = correctAnswer,
                Options = options
            };
        }

        /// <summary>
        /// 生成随机选项
        /// </summary>
        private async Task<List<string>> GenerateRandomOptionsAsync(int userId, int bookId, string correctAnswer, ClientWord currentWord, QuestionType type)
        {

            var options = new List<string> { correctAnswer };

            // 获取干扰项
            var distractors = await GetSmartDistractorsAsync(userId, bookId, currentWord, type, 3);
            options.AddRange(distractors);

            // 随机排序
            return options.OrderBy(x => _random.Next()).ToList();
        }

        /// <summary>
        /// 获取智能干扰项
        /// </summary>
        private async Task<List<string>> GetSmartDistractorsAsync(int userId, int bookId, ClientWord currentWord, QuestionType type, int count)
        {
            try
            {
                if (currentWord == null)
                {
                    return GetDefaultDistractors(type).Take(count).ToList();
                }

                var distractors = new List<string>();

                // 从同词库获取随机单词作为干扰项
                var result = await _megaWordService.GetRandomWords(bookId, count + 5);

                if (result != null && result.Success && result.Words != null && result.Words.Count > 0)
                {
                    foreach (var word in result.Words) // 现在可以正确遍历Words集合
                    {
                        if (word != null && word.WordID != currentWord.WordID)
                        {
                            string distractor = type == QuestionType.EnglishToChinese ? word.Chinese : word.English;

                            string correctAnswer = GetCorrectAnswer(currentWord, type);

                            if (!string.IsNullOrEmpty(distractor) && distractor != correctAnswer && !distractors.Contains(distractor))
                            {
                                distractors.Add(distractor);
                                if (distractors.Count >= count) break;
                            }
                        }
                    }
                }

                // 如果从同词库获取的不够，补充默认干扰项
                if (distractors.Count < count)
                {
                    var needed = count - distractors.Count;
                    var defaultDistractors = GetDefaultDistractors(type)
                        .Where(d => d != GetCorrectAnswer(currentWord, type) && !distractors.Contains(d))
                        .Take(needed)
                        .ToList();
                    distractors.AddRange(defaultDistractors);
                }

                return distractors;
            }
            catch
            {
                return GetDefaultDistractors(type).Take(count).ToList();
            }
        }

        /// <summary>
        /// 获取正确答案
        /// </summary>
        private string GetCorrectAnswer(ClientWord word, QuestionType type)
        {
            return type == QuestionType.EnglishToChinese ? word.Chinese : word.English;
        }

        /// <summary>
        /// 获取默认干扰项
        /// </summary>
        private List<string> GetDefaultDistractors(QuestionType type)
        {
            if (type == QuestionType.EnglishToChinese)
            {
                return new List<string> { "n.苹果", "n.书籍", "n.电脑", "n.手机", "n.桌子", "n.椅子", "n.水", "火", "n.太阳", "n.月亮" };
            }
            else
            {
                return new List<string> { "apple", "book", "computer", "phone", "table", "chair", "water", "fire", "sun", "moon" };
            }
        }

        #endregion

        #region 工具方法
        /// <summary>
        /// 检查答案是否正确
        /// </summary>
        public bool CheckAnswer(string userAnswer, string correctAnswer, QuestionType type)
        {
            return userAnswer?.Trim() == correctAnswer?.Trim();
        }

        /// <summary>
        /// 重置学习状态（用于测试或重新开始）
        /// </summary>
        public async Task ResetLearningStateAsync()
        {
            _currentState = new LearningState();
            _reviewWords.Clear();
            _studyWords.Clear();
            await SaveStateAsync(_currentState);
        }

        /// <summary>
        /// 获取当前学习状态
        /// </summary>
        public async Task<LearningState> GetCurrentStateAsync(int userId)
        {
            if (_currentState == null)
                await InitializeAsync(userId);
            return _currentState;
        }

        private string GetCorrectAnswer(ClientWord word, bool isReview)
        {
            return isReview ? word.English : word.Chinese;
        }
        #endregion


    }
}