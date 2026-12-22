using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public interface IUserLearningRepository
    {
        /// <summary>
        /// 调用存储过程更新用户掌握度
        /// </summary>
        /// <param name="userId">用户ID</param>
        /// <param name="wordId">单词ID</param>
        /// <param name="isCorrect">是否答对</param>
        /// <returns>新的掌握度</returns>
        Task<int> UpdateUserMasteryAsync(int userId, int wordId, bool isCorrect);


        /// <summary>
        /// 获取新单词（未学习过的）
        /// </summary>
        Task<List<ClientWord>> GetNewWordsAsync(int userId, int dailyGoal);

        /// <summary>
        /// 获取需要复习的单词
        /// </summary>
        Task<List<ClientWord>> GetReviewWordsAsync(int userId, int reviewGoal);


        Task<List<ClientWord>> GetRandomWordsAsync(int count);

        Task<bool> SlayWordAsync(int userId, int wordId, int masteryLevel = 100);
    }
}
