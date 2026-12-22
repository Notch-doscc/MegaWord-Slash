using MegaWord_Slash_BLL;
using MegaWord_Slash_DAL;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Services;
using System.Web.Services;
using System.Web.Util;

namespace MegaWord_Slash.Server
{
    /// <summary>
    /// MegaWordService 的摘要说明
    /// </summary>
    [WebService(Namespace = "http://localhost/megawordslash/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    [System.Web.Script.Services.ScriptService]
    public class MegaWordService : System.Web.Services.WebService
    {
        private readonly UserService _userService = new UserService();
        private readonly UserSubscriptionService _subscriptionService = new UserSubscriptionService(new UserSubscriptionRepository());
        private readonly WordBookService _wordBookService = new WordBookService(new WordBookRepository());
        private readonly WordService _wordService = new WordService(new WordRepository());
        private readonly UserLearningService _learningService = new UserLearningService(new UserLearningRepository());



        [WebMethod]
        public string HelloWorld()
        {
            return "Hello World";
        }

        /// <summary>
        /// 登录
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<LoginResult> Login(string username, string password)
        {
            try
            {
                return await _userService.LoginAsync(username, password);
            }
            catch (Exception ex)
            {
                return new LoginResult
                {
                    Success = false,
                    Message = $"登录失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 注册
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<RegistrationResult> Register(string username, string password)
        {
            try
            {
                return await _userService.RegisterAsync(username, password);
            }
            catch (Exception ex)
            {
                return new RegistrationResult
                {
                    Success = false,
                    Message = $"注册失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 根据ID获取用户信息
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<UserResult> GetUserById(int userId)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(userId);
                return new UserResult
                {
                    Success = true,
                    Message = "获取用户信息成功",
                    User = user
                };
            }
            catch (Exception ex)
            {
                return new UserResult
                {
                    Success = false,
                    Message = $"获取用户信息失败: {ex.Message}",
                    User = null
                };
            }
        }

        /// <summary>
        /// 删除用户
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> DeleteUser(int userId)
        {
            try
            {
                return await _userService.DeleteUserAsync(userId);
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"删除用户失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 更改密码
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> ChangePassword(int userId, string newPassword)
        {
            try
            {
                return await _userService.ChangePasswordAsync(userId, newPassword);
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更改密码失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 更改用户名
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> ChangeUsername(int userId, string newUsername)
        {
            try
            {
                return await _userService.ChangeUsernameAsync(userId, newUsername);
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更改用户名失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 获取用户积分
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<ScoreResult> GetUserScore(int userId)
        {
            try
            {
                int score = await _userService.GetUserScoreAsync(userId);
                return new ScoreResult
                {
                    Success = true,
                    Message = "获取积分成功",
                    Score = score
                };
            }
            catch (Exception ex)
            {
                return new ScoreResult
                {
                    Success = false,
                    Message = $"获取积分失败: {ex.Message}",
                    Score = 0
                };
            }
        }

        /// <summary>
        /// 更新用户积分
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> UpdateUserScore(int userId, int newScore)
        {
            try
            {
                bool success = await _userService.UpdateUserScoreAsync(userId, newScore);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "更新积分成功" : "更新积分失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更新积分失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 增加用户积分
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> AddUserScore(int userId, int scoreToAdd)
        {
            try
            {
                bool success = await _userService.AddUserScoreAsync(userId, scoreToAdd);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "增加积分成功" : "增加积分失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"增加积分失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 更新用户学习目标
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> UpdateUserGoals(int userId, int dailyGoal, int reviewGoal)
        {
            try
            {
                bool success = await _userService.UpdateUserGoalsAsync(userId, dailyGoal, reviewGoal);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "更新学习目标成功" : "更新学习目标失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更新学习目标失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 更新每日学习目标
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> UpdateDailyGoal(int userId, int dailyGoal)
        {
            try
            {
                bool success = await _userService.UpdateDailyGoalAsync(userId, dailyGoal);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "更新每日目标成功" : "更新每日目标失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更新每日目标失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 更新复习目标
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> UpdateReviewGoal(int userId, int reviewGoal)
        {
            try
            {
                bool success = await _userService.UpdateReviewGoalAsync(userId, reviewGoal);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "更新复习目标成功" : "更新复习目标失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更新复习目标失败: {ex.Message}"
                };
            }
        }


        /// <summary>
        /// 获取分页排行榜（支持搜索）
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<LeaderboardPagedResult> GetLeaderboardPaged(int pageIndex, int pageSize, string searchUsername = null)
        {
            try
            {
                // 1. 获取足够多的排行榜数据 (例如前1000名，或者全部)
                // 如果你的 _userService.GetScoreRankingAsync 支持获取全部，请传入较大的数
                var allRankings = await _userService.GetScoreRankingAsync(1000);

                // 2. 转换为 DTO
                var query = allRankings.Select((item, index) => new LeaderboardItemDTO
                {
                    Rank = index + 1,
                    UserId = item.UserID,
                    Username = item.Username,
                    Score = item.Score
                });

                // 3. 执行搜索过滤
                if (!string.IsNullOrEmpty(searchUsername))
                {
                    string searchLower = searchUsername.ToLower();
                    query = query.Where(u => u.Username.ToLower().Contains(searchLower));
                }

                // 4. 计算总数
                int totalCount = query.Count();

                // 5. 执行分页
                var pagedData = query
                    .Skip((pageIndex - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return new LeaderboardPagedResult
                {
                    Success = true,
                    Message = "获取成功",
                    Data = pagedData,
                    TotalCount = totalCount,
                    PageIndex = pageIndex,
                    PageSize = pageSize
                };
            }
            catch (Exception ex)
            {
                return new LeaderboardPagedResult
                {
                    Success = false,
                    Message = $"获取失败: {ex.Message}",
                    Data = new List<LeaderboardItemDTO>(),
                    TotalCount = 0
                };
            }
        }



        /// <summary>
        /// 获取积分排行榜
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<RankingResult> GetScoreRanking(int topCount = 10)
        {
            try
            {
                var ranking = await _userService.GetScoreRankingAsync(topCount);
                return new RankingResult
                {
                    Success = true,
                    Message = "获取排行榜成功",
                    Ranking = ranking
                };
            }
            catch (Exception ex)
            {
                return new RankingResult
                {
                    Success = false,
                    Message = $"获取排行榜失败: {ex.Message}",
                    Ranking = new List<UserScoreRanking>()
                };
            }
        }

        /// <summary>
        /// 检查用户名是否存在
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<CheckResult> CheckUsernameExists(string username)
        {
            try
            {
                // 这里需要调用UserService中的检查用户名方法
                // 暂时返回false
                bool exists = false;
                return new CheckResult
                {
                    Success = true,
                    Exists = exists,
                    Message = exists ? "用户名已存在" : "用户名可用"
                };
            }
            catch (Exception ex)
            {
                return new CheckResult
                {
                    Success = false,
                    Exists = false,
                    Message = $"检查用户名失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 重置用户密码
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> ResetPassword(int userId, string newPassword)
        {
            try
            {
                // 直接调用更改密码方法
                return await _userService.ChangePasswordAsync(userId, newPassword);
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"重置密码失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 获取用户统计信息
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<UserStatsResult> GetUserStats(int userId)
        {
            try
            {
                var user = await _userService.GetUserByIdAsync(userId);
                int score = await _userService.GetUserScoreAsync(userId);

                return new UserStatsResult
                {
                    Success = true,
                    Message = "获取统计信息成功",
                    UserId = userId,
                    Username = user.Username,
                    DailyGoal = user.DailyGoal,
                    ReviewGoal = user.ReviewGoal,
                    Score = score,
                    CreatedAt = user.CreatedAt
                };
            }
            catch (Exception ex)
            {
                return new UserStatsResult
                {
                    Success = false,
                    Message = $"获取统计信息失败: {ex.Message}"
                };
            }
        }


        
        /// <summary>
        /// 获取单词详情
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordDetailResult> GetWordById(int wordId)
        {
            try
            {
                var word = await _wordService.GetWordByIdAsync(wordId);
                return new WordDetailResult
                {
                    Success = true,
                    Message = "获取单词详情成功",
                    Word = word
                };
            }
            catch (Exception ex)
            {
                return new WordDetailResult
                {
                    Success = false,
                    Message = $"获取单词详情失败: {ex.Message}",
                    Word = null
                };
            }
        }


        /// <summary>
        /// 获取随机单词
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordListResult> GetRandomWords(int bookId, int count)
        {
            try
            {
                var words = await _wordService.GetRandomWordsAsync(bookId, count);
                return new WordListResult
                {
                    Success = true,
                    Message = $"获取{count}个随机单词成功",
                    Words = words,
                    Count = words.Count,
                    BookId = bookId
                };
            }
            catch (Exception ex)
            {
                return new WordListResult
                {
                    Success = false,
                    Message = $"获取随机单词失败: {ex.Message}",
                    Words = new List<Word>(),
                    Count = 0,
                    BookId = bookId
                };
            }
        }

        /// <summary>
        /// 创建新单词
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> CreateWord(int bookId, string english, string chinese)
        {
            try
            {
                int wordId = await _wordService.CreateWordAsync(bookId, english, chinese);
                return new OperationResult
                {
                    Success = true,
                    Message = "单词创建成功",
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"创建单词失败: {ex.Message}",
                };
            }
        }

        /// <summary>
        /// 批量创建单词
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordBatchResult> CreateWordsBatch(int bookId, WordPair[] wordPairs)
        {
            try
            {
                var pairs = wordPairs.Select(wp => (wp.English, wp.Chinese)).ToList();
                bool success = await _wordService.CreateWordsBatchAsync(bookId, pairs);
                return new WordBatchResult
                {
                    Success = success,
                    Message = success ? "批量创建单词成功" : "批量创建单词失败",
                    BookId = bookId,
                    ProcessedCount = wordPairs.Length
                };
            }
            catch (Exception ex)
            {
                return new WordBatchResult
                {
                    Success = false,
                    Message = $"批量创建单词失败: {ex.Message}",
                    BookId = bookId,
                    ProcessedCount = 0
                };
            }
        }

        /// <summary>
        /// 更新单词
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> UpdateWord(int wordId, string english, string chinese)
        {
            try
            {
                bool success = await _wordService.UpdateWordAsync(wordId, english, chinese);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "单词更新成功" : "单词更新失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更新单词失败: {ex.Message}"
                };
            }
        }

        /// <summary>
        /// 删除单词
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> DeleteWord(int wordId)
        {
            try
            {
                bool success = await _wordService.DeleteWordAsync(wordId);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "单词删除成功" : "单词删除失败"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"删除单词失败: {ex.Message}"
                };
            }
        }


 
        /// <summary>
        /// 处理熟练度
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="wordId"></param>
        /// <param name="isCorrect"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<int> ProcessAnswerAsync(int userId, int wordId, bool isCorrect)
        {
            try
            {
                return await _learningService.ProcessAnswerAsync(userId, wordId, isCorrect);
            }
            catch (Exception ex)
            {
                throw new Exception($"处理答题结果失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 斩杀单词 - 将单词熟练度设置为指定值
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="wordId">单词ID</param>
        /// <param name="masteryLevel">熟练度(默认100)</param>
        /// <returns>操作结果</returns>
        /// <exception cref="Exception"></exception>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> SlayWordAsync(int userId, int wordId, int masteryLevel = 100)
        {
            try
            {
                return await _learningService.SlayWordAsync(userId, wordId, masteryLevel);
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


        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<List<ClientWord>> GetNewWords(int userId, int dailyGoal)
        {
            try
            {
                return await _learningService.GetNewWordsAsync(userId, dailyGoal);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取新单词失败: {ex.Message}");
            }
        }


        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<List<ClientWord>> GetReviewWords(int userId, int reviewGoal)
        {
            try
            {
                return await _learningService.GetReviewWordsAsync(userId, reviewGoal);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取复习单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取词库列表（包含订阅状态）
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordBookListResult> GetWordBooks(int? userId = null, bool isPublicOnly = true)
        {
            try
            {
                var wordBooks = await _wordBookService.GetWordBooksAsync(userId, isPublicOnly);

                return new WordBookListResult
                {
                    Success = true,
                    Message = "获取词库列表成功",
                    WordBooks = wordBooks,
                    Count = wordBooks.Count
                };
            }
            catch (Exception ex)
            {
                return new WordBookListResult
                {
                    Success = false,
                    Message = $"获取词库列表失败: {ex.Message}",
                    WordBooks = new List<WordBook>(),
                    Count = 0
                };
            }
        }


        /// <summary>
        /// 添加词库
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordBookOperationResult> AddWordBook(string bookName, string description, bool isPublic, int createdBy)
        {
            try
            {
                // 直接调用Repository添加词库
                int bookId = await _wordBookService.AddWordBookAsync(bookName, description, isPublic, createdBy);

                return new WordBookOperationResult
                {
                    Success = true,
                    Message = "词库添加成功",
                    BookID = bookId
                };
            }
            catch (Exception ex)
            {
                return new WordBookOperationResult
                {
                    Success = false,
                    Message = $"添加词库失败: {ex.Message}",
                    BookID = 0
                };
            }
        }



        /// <summary>
        /// 更新词库
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordBookOperationResult> UpdateWordBook(int bookId, string bookName, string description, bool isPublic, int currentUserId)
        {
            try
            {
                // 直接调用Repository更新词库
                bool success = await _wordBookService.UpdateWordBookAsync(bookId, bookName, description, isPublic, currentUserId);

                return new WordBookOperationResult
                {
                    Success = success,
                    Message = success ? "词库更新成功" : "更新失败，可能是权限不足或词库不存在",
                    BookID = bookId
                };
            }
            catch (Exception ex)
            {
                return new WordBookOperationResult
                {
                    Success = false,
                    Message = $"更新词库失败: {ex.Message}",
                    BookID = bookId
                };
            }
        }

        /// <summary>
        /// 搜索词库中的单词
        /// </summary>
        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<WordSearchResult> SearchWords(int bookId, string searchText = null)
        {
            try
            {
                var result = await _wordService.SearchWordsAsync(bookId, searchText);
                return result;
            }
            catch (Exception ex)
            {
                return new WordSearchResult
                {
                    Success = false,
                    Message = $"服务器错误: {ex.Message}",
                    Words = new List<WordItem>(),
                    Count = 0,
                    BookID = bookId,
                    SearchText = searchText
                };
            }
        }


        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<SubscriptionResult> CreateSubscription(int userId, int bookId, bool isActive = true)
        {
            try
            {
                int subscriptionId = await _subscriptionService.CreateSubscriptionAsync(userId, bookId, isActive);

                return new SubscriptionResult
                {
                    Success = true,
                    IsSubscribed = true,
                    SubscriptionId = subscriptionId,
                    Action = "订阅"
                };
            }
            catch (InvalidOperationException)
            {
                return new SubscriptionResult
                {
                    Success = false,
                    IsSubscribed = false,
                    SubscriptionId = 0,
                    Action = "订阅"
                };
            }
            catch (Exception)
            {
                return new SubscriptionResult
                {
                    Success = false,
                    IsSubscribed = false,
                    SubscriptionId = 0,
                    Action = "订阅"
                };
            }
        }



        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> UpdateSubscriptionStatus(int subscriptionId, bool isActive)
        {
            try
            {
                bool success = await _subscriptionService.UpdateSubscriptionStatusAsync(subscriptionId, isActive);

                if (success)
                {
                    string statusText = isActive ? "激活" : "暂停";
                    return new OperationResult
                    {
                        Success = true,
                        Message = $"订阅状态已{statusText}"
                    };
                }
                else
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "更新订阅状态失败"
                    };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"更新订阅状态失败: {ex.Message}"
                };
            }
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<OperationResult> DeleteSubscription(int subscriptionId)
        {
            try
            {
                bool success = await _subscriptionService.DeleteSubscriptionAsync(subscriptionId);

                if (success)
                {
                    return new OperationResult
                    {
                        Success = true,
                        Message = "取消订阅成功"
                    };
                }
                else
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message = "取消订阅失败"
                    };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = $"删除订阅失败: {ex.Message}"
                };
            }
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<CheckResult> CheckSubscriptionStatus(int userId, int bookId)
        {
            try
            {
                bool isSubscribed = await _subscriptionService.CheckSubscriptionStatusAsync(userId, bookId);

                return new CheckResult
                {
                    Success = true,
                    Exists = isSubscribed,
                    Message = isSubscribed ? "已订阅该词库" : "未订阅该词库"
                };
            }
            catch (Exception ex)
            {
                return new CheckResult
                {
                    Success = false,
                    Exists = false,
                    Message = $"检查订阅状态失败: {ex.Message}"
                };
            }
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public async Task<SubscriptionOperationResult> SubscribeOrUnsubscribe(int userId, int bookId)
        {
            try
            {
                var result = await _subscriptionService.SubscribeOrUnsubscribeAsync(userId, bookId);

                return new SubscriptionOperationResult
                {
                    Success = result.Success,
                    IsSubscribed = result.IsSubscribed,
                    SubscriptionId = result.SubscriptionId,
                    Action = result.Action,
                    Message = result.Success ? $"{result.Action}成功" : $"{result.Action}失败"
                };
            }
            catch (Exception ex)
            {
                return new SubscriptionOperationResult
                {
                    Success = false,
                    IsSubscribed = false,
                    SubscriptionId = 0,
                    Action = "操作",
                    Message = $"订阅操作失败: {ex.Message}"
                };
            }
        }


    }


    // 结果类定义
    public class UserResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public User User { get; set; }
    }

    public class ScoreResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Score { get; set; }
    }

    public class RankingResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<UserScoreRanking> Ranking { get; set; }
    }

    public class CheckResult
    {
        public bool Success { get; set; }
        public bool Exists { get; set; }
        public string Message { get; set; }
    }


    public class UserStatsResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; }
        public int DailyGoal { get; set; }
        public int ReviewGoal { get; set; }
        public int Score { get; set; }
        public DateTime CreatedAt { get; set; }
    }
    /// <summary>
    /// 订阅操作结果
    /// </summary>
    public class SubscriptionOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int SubscriptionId { get; set; }
        public bool IsSubscribed { get; set; }
        public string Action { get; set; }
    }

    /// <summary>
    /// 订阅列表结果
    /// </summary>
    public class SubscriptionListResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<UserSubscriptions> Subscriptions { get; set; }
    }

    /// <summary>
    /// 订阅状态结果
    /// </summary>
    public class SubscriptionStatusResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public bool IsSubscribed { get; set; }
        public int UserId { get; set; }
        public int BookId { get; set; }
    }

    /// <summary>
    /// 订阅数量结果
    /// </summary>
    public class SubscriptionCountResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Count { get; set; }
        public int UserId { get; set; }
    }


    /// <summary>
    /// 单词详情结果
    /// </summary>
    public class WordDetailResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public Word Word { get; set; }
    }

    /// <summary>
    /// 单词列表结果
    /// </summary>
    public class WordListResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<Word> Words { get; set; }
        public int Count { get; set; }
        public int BookId { get; set; }
        public string Keyword { get; set; }
    }

    /// <summary>
    /// 单词操作结果
    /// </summary>
    public class WordOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int WordId { get; set; }
        public int BookId { get; set; }
    }

    /// <summary>
    /// 单词批量操作结果
    /// </summary>
    public class WordBatchResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int BookId { get; set; }
        public int ProcessedCount { get; set; }
    }

    /// <summary>
    /// 单词统计结果
    /// </summary>
    public class WordStatsResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int BookId { get; set; }
        public int TotalWords { get; set; }
    }

    /// <summary>
    /// 单词对（用于批量创建）
    /// </summary>
    public class WordPair
    {
        public string English { get; set; }
        public string Chinese { get; set; }
    }


    public class WordBookListResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<WordBook> WordBooks { get; set; }
        public int Count { get; set; }
    }

    public class WordBookOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int BookID { get; set; }
    }


    public class LeaderboardPagedResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<LeaderboardItemDTO> Data { get; set; }
        public int TotalCount { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
    }

    /// <summary>
    /// 单条排行信息 DTO
    /// </summary>
    public class LeaderboardItemDTO
    {
        public int Rank { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; }
        public int Score { get; set; }
    }

}