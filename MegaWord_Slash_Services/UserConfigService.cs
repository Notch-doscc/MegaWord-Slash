using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MegaWord_Slash_Services
{
    public class UserConfigService
    {
        private static readonly string UserConfigPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MegaWordSlash",
            "userconfig.json"
        );

        /// <summary>
        /// 保存用户配置
        /// </summary>
        public async Task<bool> SaveUserConfigAsync(UserConfig userConfig)
        {
            try
            {
                // 确保目录存在
                string directory = Path.GetDirectoryName(UserConfigPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 序列化为JSON并保存
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                string json = JsonSerializer.Serialize(userConfig, options);
                File.WriteAllText(UserConfigPath, json);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Err.{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 加载用户配置
        /// </summary>
        public async Task<UserConfig> LoadUserConfigAsync()
        {
            try
            {
                if (!File.Exists(UserConfigPath))
                {
                    var defaultConfig = CreateDefaultConfig();
                    await SaveUserConfigAsync(defaultConfig);
                    return defaultConfig;
                }

                // 读取现有配置
                string json = File.ReadAllText(UserConfigPath);
                var config = JsonSerializer.Deserialize<UserConfig>(json);

                // 如果反序列化失败，返回默认配置
                return config ?? CreateDefaultConfig();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Err.{ex.Message}");
                return CreateDefaultConfig();
            }
        }

        /// <summary>
        /// 将要删除的方法
        /// </summary>
        /// <returns></returns>
        public async Task<UserConfig> Xinyonghu()
        {
             var defaultConfig = new UserConfig
             {
                 UserID = 2,
                 PasswordHash = HashPassword("123"), // 默认密码"123"的哈希
                 RememberMe = false
             }; ;
             await SaveUserConfigAsync(defaultConfig);
            return defaultConfig;
        }
        public async Task<UserConfig> CreatNew(int userId, string pwd)
        {
            var defaultConfig = new UserConfig
            {
                UserID = userId,
                PasswordHash = HashPassword(pwd), // 默认密码"123"的哈希
                RememberMe = true
            }; ;
            await SaveUserConfigAsync(defaultConfig);
            return defaultConfig;
        }

        /// <summary>
        /// 创建默认配置（UserID=1, PasswordHash=123的哈希）
        /// </summary>
        private UserConfig CreateDefaultConfig()
        {
            return new UserConfig
            {
                UserID = 0,
                PasswordHash = HashPassword(""), // 默认密码"123"的哈希
                RememberMe = false
            };
        }

        /// <summary>
        /// 密码哈希化（SHA256）
        /// </summary>
        public string HashPassword(string password)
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

        /// <summary>
        /// 验证密码
        /// </summary>
        public bool VerifyPassword(string passwordHash, string storedHash)
        {
            return passwordHash == storedHash;
        }

        /// <summary>
        /// 更新用户密码
        /// </summary>
        public async Task<bool> UpdateUserPasswordAsync(int userId, string newPassword)
        {
            try
            {
                var config = await LoadUserConfigAsync();
                config.PasswordHash = HashPassword(newPassword);

                return await SaveUserConfigAsync(config);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Err.{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取配置文件路径
        /// </summary>
        public string GetConfigFilePath()
        {
            return UserConfigPath;
        }
    }


    public class UserConfig
    {
        public int UserID { get; set; } = 1;
        public string PasswordHash { get; set; } = "";
        public bool RememberMe { get; set; } = false;
    }
}
