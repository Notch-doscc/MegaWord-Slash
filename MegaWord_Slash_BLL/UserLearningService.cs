using MegaWord_Slash_DAL;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MegaWord_Slash_BLL
{
    public class UserLearningService
    {
        private readonly IUserLearningRepository _userLearningRepository;

        public UserLearningService(IUserLearningRepository userLearningRepository)
        {
            _userLearningRepository = userLearningRepository;
        }

        public UserLearningService()
        {
            _userLearningRepository = new UserLearningRepository(); 
        }



        /// <summary>
        /// 处理用户答题结果并更新掌握度
        /// </summary>
        public async Task<int> ProcessAnswerAsync(int userId, int wordId, bool isCorrect)
        {
            try
            {
                return await _userLearningRepository.UpdateUserMasteryAsync(userId, wordId, isCorrect);
            }
            catch (Exception ex)
            {
                throw new Exception($"处理答题结果失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 获取用户的新单词（未学习过的）
        /// </summary>
        public async Task<List<ClientWord>> GetNewWordsAsync(int userId, int dailyGoal)
        {
            try
            {
                return await _userLearningRepository.GetNewWordsAsync(userId, dailyGoal);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取新单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取用户需要复习的单词
        /// </summary>
        public async Task<List<ClientWord>> GetReviewWordsAsync(int userId, int reviewGoal)
        {
            try
            {
                return await _userLearningRepository.GetReviewWordsAsync(userId, reviewGoal);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取复习单词失败: {ex.Message}");
            }
        }



        /// <summary>
        /// 获取随机单词
        /// </summary>
        public async Task<List<ClientWord>> GetRandomWordsAsync(int count)
        {
            try
            {
                return await _userLearningRepository.GetRandomWordsAsync(count);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取随机单词失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 斩杀单词 - 将单词熟练度设置为指定值
        /// 如果记录不存在则创建，存在则更新
        /// </summary>
        public async Task<OperationResult> SlayWordAsync(int userId, int wordId, int masteryLevel = 100)
        {
            try
            {
                // 验证输入参数
                if (userId <= 0 || wordId <= 0)
                {
                    return new OperationResult { Success = false, Message = "用户ID或单词ID无效" };
                }

                if (masteryLevel < 0 || masteryLevel > 100)
                {
                    return new OperationResult { Success = false, Message = "熟练度必须在0-100之间" };
                }

                // 调用DAL层方法
                bool success = await _userLearningRepository.SlayWordAsync(userId, wordId, masteryLevel);

                if (success)
                {
                    return new OperationResult
                    {
                        Success = true,
                        Message = $"斩杀成功！熟练度已设置为{masteryLevel}"
                    };
                }
                else
                {
                    return new OperationResult { Success = false, Message = "斩杀单词失败" };
                }
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = $"斩杀单词异常: {ex.Message}" };
            }
        }
    }
}