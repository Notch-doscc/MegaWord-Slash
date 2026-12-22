using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public class UserRepository : IUserRepository
    {
        /// <summary>
        /// 通过ID获取用户
        /// </summary>
        public async Task<User> GetUserByIdAsync(int userId)
        {
            try
            {
                string sql = @"
                SELECT UserID, Username, PasswordHash, DailyGoal, ReviewGoal, Score, CreatedAt 
                FROM Users 
                WHERE UserID = @UserID";

                var parameters = new SqlParameter[]
                {
                new SqlParameter("@UserID", userId)
                };

                var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);

                if (dataTable.Rows.Count > 0)
                {
                    return DataRowToUser(dataTable.Rows[0]);
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception($"获取用户信息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查用户名是否存在
        /// </summary>
        public async Task<bool> UsernameExistsAsync(string username)
        {
            const string sql = "SELECT COUNT(*) FROM Users WHERE Username = @Username";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    var result = await command.ExecuteScalarAsync();
                    return Convert.ToInt32(result) > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"检查用户名存在性失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 创建用户
        /// </summary>
        public async Task<int> CreateUserAsync(User user)
        {
            const string sql = @"
                INSERT INTO Users (Username, PasswordHash, DailyGoal, ReviewGoal, Score, CreatedAt)
                VALUES (@Username, @PasswordHash, @DailyGoal, @ReviewGoal, @Score, @CreatedAt);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Username", user.Username);
                    command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
                    command.Parameters.AddWithValue("@DailyGoal", user.DailyGoal);
                    command.Parameters.AddWithValue("@ReviewGoal", user.ReviewGoal);
                    command.Parameters.AddWithValue("@Score", user.Score);
                    command.Parameters.AddWithValue("@CreatedAt", user.CreatedAt);

                    var result = await command.ExecuteScalarAsync();
                    return Convert.ToInt32(result);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"创建用户失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 根据用户名获取用户
        /// </summary>
        public async Task<User> GetUserByUsernameAsync(string username)
        {
            const string sql = "SELECT * FROM Users WHERE Username = @Username";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return new User
                            {
                                UserID = reader.GetInt32(0),
                                Username = reader.GetString(1),
                                PasswordHash = reader.GetString(2),
                                DailyGoal = reader.GetInt32(3),
                                ReviewGoal = reader.GetInt32(4),
                                Score = reader.GetInt32(5),
                                CreatedAt = reader.GetDateTime(6)
                            };
                        }
                        return null;
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"获取用户失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 删除用户
        /// </summary>
        public async Task<bool> DeleteUserAsync(int userId)
        {
            const string sql = "DELETE FROM Users WHERE UserID = @UserID";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    int result = await command.ExecuteNonQueryAsync();
                    return result > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"删除用户失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新密码
        /// </summary>
        public async Task<bool> UpdatePasswordAsync(int userId, string newPasswordHash)
        {
            const string sql = "UPDATE Users SET PasswordHash = @PasswordHash WHERE UserID = @UserID";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    command.Parameters.AddWithValue("@PasswordHash", newPasswordHash);
                    int result = await command.ExecuteNonQueryAsync();
                    return result > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"更新密码失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新用户名
        /// </summary>
        public async Task<bool> UpdateUsernameAsync(int userId, string newUsername)
        {
            const string sql = "UPDATE Users SET Username = @Username WHERE UserID = @UserID";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    command.Parameters.AddWithValue("@Username", newUsername);
                    int result = await command.ExecuteNonQueryAsync();
                    return result > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"更新用户名失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取用户积分
        /// </summary>
        public async Task<int> GetUserScoreAsync(int userId)
        {
            const string sql = "SELECT Score FROM Users WHERE UserID = @UserID";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    var result = await command.ExecuteScalarAsync();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"获取用户积分失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新用户积分
        /// </summary>
        public async Task<bool> UpdateUserScoreAsync(int userId, int newScore)
        {
            const string sql = "UPDATE Users SET Score = @Score WHERE UserID = @UserID";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    command.Parameters.AddWithValue("@Score", newScore);
                    int result = await command.ExecuteNonQueryAsync();
                    return result > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"更新用户积分失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 增加用户积分
        /// </summary>
        public async Task<bool> AddUserScoreAsync(int userId, int scoreToAdd)
        {
            const string sql = "UPDATE Users SET Score = Score + @ScoreToAdd WHERE UserID = @UserID";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@UserID", userId);
                    command.Parameters.AddWithValue("@ScoreToAdd", scoreToAdd);
                    int result = await command.ExecuteNonQueryAsync();
                    return result > 0;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"增加用户积分失败: {ex.Message}");
            }
        }




        /// <summary>
        /// 更新用户学习目标
        /// </summary>
        public async Task<bool> UpdateUserGoalsAsync(int userId, int dailyGoal, int reviewGoal)
        {
            try
            {
                // 验证目标值
                if (dailyGoal <= 0 || dailyGoal > 9999)
                    throw new ArgumentException("每日目标必须在1-9999之间");

                if (reviewGoal <= 0 || reviewGoal > 9999)
                    throw new ArgumentException("复习目标必须在1-9999之间");

                string sql = @"
                UPDATE Users 
                SET DailyGoal = @DailyGoal, 
                    ReviewGoal = @ReviewGoal 
                WHERE UserID = @UserID";

                var parameters = new SqlParameter[]
                {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@DailyGoal", dailyGoal),
                new SqlParameter("@ReviewGoal", reviewGoal)
                };

                int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
                return result > 0;
            }
            catch (Exception ex)
            {
                throw new Exception($"更新学习目标失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新每日学习目标
        /// </summary>
        public async Task<bool> UpdateDailyGoalAsync(int userId, int dailyGoal)
        {
            try
            {
                // 验证目标值
                if (dailyGoal <= 0 || dailyGoal > 9999)
                    throw new ArgumentException("每日目标必须在1-9999之间");

                string sql = "UPDATE Users SET DailyGoal = @DailyGoal WHERE UserID = @UserID";

                var parameters = new SqlParameter[]
                {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@DailyGoal", dailyGoal)
                };

                int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
                return result > 0;
            }
            catch (Exception ex)
            {
                throw new Exception($"更新每日目标失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 更新复习目标
        /// </summary>
        public async Task<bool> UpdateReviewGoalAsync(int userId, int reviewGoal)
        {
            try
            {
                // 验证目标值
                if (reviewGoal <= 0 || reviewGoal > 9999)
                    throw new ArgumentException("复习目标必须在1-9999之间");

                string sql = "UPDATE Users SET ReviewGoal = @ReviewGoal WHERE UserID = @UserID";

                var parameters = new SqlParameter[]
                {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@ReviewGoal", reviewGoal)
                };

                int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
                return result > 0;
            }
            catch (Exception ex)
            {
                throw new Exception($"更新复习目标失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取积分排行榜
        /// </summary>
        public async Task<List<UserScoreRanking>> GetScoreRankingAsync(int topCount = 10)
        {
            const string sql = @"
            SELECT TOP (@TopCount) 
                UserID, Username, Score
            FROM Users 
            ORDER BY Score DESC, UserID ASC";

            try
            {
                using (var connection = await DBHelper.CreateConnectionAsync())
                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@TopCount", topCount);

                    var rankings = new List<UserScoreRanking>();
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        int rank = 1;
                        while (await reader.ReadAsync())
                        {
                            rankings.Add(new UserScoreRanking
                            {
                                Rank = rank++,
                                UserID = reader.GetInt32(0),
                                Username = reader.GetString(1),
                                Score = reader.GetInt32(2)
                            });
                        }
                    }
                    return rankings;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"获取积分排行榜失败: {ex.Message}");
            }
        }
        // 辅助方法：DataRow转User
        private User DataRowToUser(DataRow row)
        {
            return new User
            {
                UserID = Convert.ToInt32(row["UserID"]),
                Username = row["Username"].ToString(),
                PasswordHash = row["PasswordHash"].ToString(),
                DailyGoal = Convert.ToInt32(row["DailyGoal"]),
                ReviewGoal = Convert.ToInt32(row["ReviewGoal"]),
                Score = Convert.ToInt32(row["Score"]),
                CreatedAt = Convert.ToDateTime(row["CreatedAt"])
            };
        }
    }
}