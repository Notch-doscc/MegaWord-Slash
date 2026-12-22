using MegaWord_Slash_Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public interface IUserRepository
    {
        Task<User> GetUserByIdAsync(int userId);
        Task<bool> UsernameExistsAsync(string username);
        Task<int> CreateUserAsync(User user);
        Task<User> GetUserByUsernameAsync(string username);
        Task<bool> DeleteUserAsync(int userId);
        Task<bool> UpdatePasswordAsync(int userId, string newPasswordHash);
        Task<bool> UpdateUsernameAsync(int userId, string newUsername);

        Task<int> GetUserScoreAsync(int userId);
        Task<bool> UpdateUserScoreAsync(int userId, int newScore);
        Task<bool> AddUserScoreAsync(int userId, int scoreToAdd);
        Task<bool> UpdateUserGoalsAsync(int userId, int dailyGoal, int reviewGoal);

        Task<bool> UpdateDailyGoalAsync(int userId, int dailyGoal);
        Task<bool> UpdateReviewGoalAsync(int userId, int reviewGoal);
        Task<List<UserScoreRanking>> GetScoreRankingAsync(int topCount = 10);
    }

    public class UserScoreRanking
    {
        public int Rank { get; set; }
        public int UserID { get; set; }
        public string Username { get; set; }
        public int Score { get; set; }
    }
}