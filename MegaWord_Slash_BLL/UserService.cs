using MegaWord_Slash_DAL;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_BLL
{
    public class UserService
    {
        private readonly IUserRepository _userRepository;

        public UserService()
        {
            _userRepository = new UserRepository();
        }
        /// <summary>
        /// 根据ID获取用户信息
        /// </summary>
        public async Task<User> GetUserByIdAsync(int userId)
        {
            try
            {
                var user = await _userRepository.GetUserByIdAsync(userId);
                if (user == null)
                {
                    throw new Exception("用户不存在");
                }
                return user;
            }
            catch (Exception ex)
            {
                throw new Exception($"获取用户信息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 用户注册
        /// </summary>
        public async Task<RegistrationResult> RegisterAsync(string username, string password)
        {
            
            try
            {
                // 验证输入
                if (string.IsNullOrWhiteSpace(username))
                    return new RegistrationResult { Success = false, Message = "用户名不能为空" };

                if (string.IsNullOrWhiteSpace(password))
                    return new RegistrationResult { Success = false, Message = "密码不能为空" };

                // 检查用户名是否已存在
                bool exists = await _userRepository.UsernameExistsAsync(username);
                if (exists)
                    return new RegistrationResult { Success = false, Message = "用户名已存在" };

                // 密码哈希化
                string passwordHash = HashPassword(password);

                // 创建用户
                var user = new User
                {
                    Username = username,
                    PasswordHash = passwordHash,
                    DailyGoal = 20,
                    ReviewGoal = 10,
                    Score = 0,
                    CreatedAt = DateTime.Now
                };

                int userId = await _userRepository.CreateUserAsync(user);

                return new RegistrationResult
                {
                    Success = true,
                    Message = "注册成功",
                    UserId = userId
                };
            }
            catch (Exception ex)
            {
                return new RegistrationResult { Success = false, Message = $"注册失败: {ex.Message}" };
            }
        }

        /// <summary>
        /// 用户登录
        /// </summary>
        public async Task<LoginResult> LoginAsync(string username, string password)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(username))
                    return new LoginResult { Success = false, Message = "请输入用户名" };

                if (string.IsNullOrWhiteSpace(password))
                    return new LoginResult { Success = false, Message = "请输入密码" };

                // 获取用户
                var user = await _userRepository.GetUserByUsernameAsync(username);
                if (user == null)
                    return new LoginResult { Success = false, Message = "用户名或密码错误" };

                // 验证密码
                string inputHash = HashPassword(password);
                bool passwordValid = user.PasswordHash == inputHash;

                if (!passwordValid)
                    return new LoginResult { Success = false, Message = "用户名或密码错误" };

                return new LoginResult
                {
                    Success = true,
                    Message = "登录成功",
                    User = user
                };
            }
            catch (Exception ex)
            {
                return new LoginResult { Success = false, Message = $"登录失败: {ex.Message}" };
            }
        }

        /// <summary>
        /// 删除用户
        /// </summary>
        public async Task<OperationResult> DeleteUserAsync(int userId)
        {
            try
            {
                bool success = await _userRepository.DeleteUserAsync(userId);
                return new OperationResult
                {
                    Success = success,
                    Message = success ? "用户删除成功" : "用户不存在"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = $"删除失败: {ex.Message}" };
            }
        }

        /// <summary>
        /// 更改密码
        /// </summary>
        public async Task<OperationResult> ChangePasswordAsync(int userId, string newPassword)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(newPassword))
                    return new OperationResult { Success = false, Message = "新密码不能为空" };

                string newPasswordHash = HashPassword(newPassword);
                bool success = await _userRepository.UpdatePasswordAsync(userId, newPasswordHash);

                return new OperationResult
                {
                    Success = success,
                    Message = success ? "密码修改成功" : "用户不存在"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = $"修改密码失败: {ex.Message}" };
            }
        }

        /// <summary>
        /// 更改用户名
        /// </summary>
        public async Task<OperationResult> ChangeUsernameAsync(int userId, string newUsername)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(newUsername))
                    return new OperationResult { Success = false, Message = "新用户名不能为空" };

                // 检查新用户名是否已存在
                bool exists = await _userRepository.UsernameExistsAsync(newUsername);
                if (exists)
                    return new OperationResult { Success = false, Message = "用户名已存在" };

                bool success = await _userRepository.UpdateUsernameAsync(userId, newUsername);

                return new OperationResult
                {
                    Success = success,
                    Message = success ? "用户名修改成功" : "用户不存在"
                };
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = $"修改用户名失败: {ex.Message}" };
            }
        }


        /// <summary>
        /// 获取用户积分
        /// </summary>
        public async Task<int> GetUserScoreAsync(int userId)
        {
            try
            {
                return await _userRepository.GetUserScoreAsync(userId);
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
            try
            {
                return await _userRepository.UpdateUserScoreAsync(userId, newScore);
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
            try
            {
                return await _userRepository.AddUserScoreAsync(userId, scoreToAdd);
            }
            catch (Exception ex)
            {
                throw new Exception($"增加用户积分失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新用户学习目标（总方法）
        /// </summary>
        public async Task<bool> UpdateUserGoalsAsync(int userId, int dailyGoal, int reviewGoal)
        {
            try
            {
                // 验证用户存在
                var user = await _userRepository.GetUserByIdAsync(userId);
                if (user == null)
                {
                    throw new Exception("用户不存在");
                }

                // 验证目标值合理性
                if (dailyGoal <= 0 || dailyGoal > 9999)
                {
                    throw new ArgumentException("每日学习目标必须在1-9999之间");
                }

                if (reviewGoal <= 0 || reviewGoal > 9999)
                {
                    throw new ArgumentException("每日复习目标必须在1-9999之间");
                }

                return await _userRepository.UpdateUserGoalsAsync(userId, dailyGoal, reviewGoal);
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
                var user = await _userRepository.GetUserByIdAsync(userId);
                if (user == null)
                {
                    throw new Exception("用户不存在");
                }

                if (dailyGoal <= 0 || dailyGoal > 9999)
                {
                    throw new ArgumentException("每日学习目标必须在1-9999之间");
                }

                return await _userRepository.UpdateDailyGoalAsync(userId, dailyGoal);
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
                var user = await _userRepository.GetUserByIdAsync(userId);
                if (user == null)
                {
                    throw new Exception("用户不存在");
                }

                if (reviewGoal <= 0 || reviewGoal > 9999)
                {
                    throw new ArgumentException("每日复习目标必须在1-9999之间");
                }

                return await _userRepository.UpdateReviewGoalAsync(userId, reviewGoal);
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
            try
            {
                return await _userRepository.GetScoreRankingAsync(topCount);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取积分排行榜失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 密码哈希化（SHA256）
        /// </summary>
        private string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }



}