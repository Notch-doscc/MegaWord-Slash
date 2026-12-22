using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MegaWord_Slash_Services
{
    public class SettingsService
    {
        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MegaWordSlash",
            "settings.json"
        );

        /// <summary>
        /// 保存设置到文件
        /// </summary>  
        public async Task<bool> SaveSettingsAsync(AppSettings settings)
        {
            try
            {
                // 确保目录存在
                string directory = Path.GetDirectoryName(SettingsFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // 序列化为JSON并保存
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                string json = JsonSerializer.Serialize(settings, options);
                File.WriteAllText(SettingsFilePath, json);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"保存设置失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 从文件加载设置
        /// </summary>
        public async Task<AppSettings> LoadSettingsAsync()
        {
            try
            {
                if (!File.Exists(SettingsFilePath))
                {
                    var defaultSettings = CreateDefaultSettings();
                    await SaveSettingsAsync(defaultSettings);
                    return new AppSettings(); // 返回默认设置
                }

                string json = File.ReadAllText(SettingsFilePath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                return settings ?? CreateDefaultSettings();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载设置失败: {ex.Message}");
                return CreateDefaultSettings();
            }
        }



        /// <summary>
        /// 创建默认设置（全部为true）
        /// </summary>
        private AppSettings CreateDefaultSettings()
        {
            return new AppSettings
            {
                AutoPlaySound = true,
                EnableSoundEffects = true,
                EnableTranslation = true,
                ShowScoreRanking = true
            };
        }

        /// <summary>
        /// 检查是否是初次使用（配置文件不存在）
        /// </summary>
        public bool IsFirstTimeUse()
        {
            return !File.Exists(SettingsFilePath);
        }

        /// <summary>
        /// 重置为默认设置
        /// </summary>
        public async Task<bool> ResetToDefaultSettingsAsync()
        {
            try
            {
                var defaultSettings = CreateDefaultSettings();
                return await SaveSettingsAsync(defaultSettings);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"重置设置失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 获取设置文件路径（用于调试）
        /// </summary>
        public string GetSettingsFilePath()
        {
            return SettingsFilePath;
        }
    }


    public class AppSettings
    {
        /// <summary>
        /// 允许自动发音
        /// </summary>
        public bool AutoPlaySound { get; set; } = true;

        /// <summary>
        /// 启用音效
        /// </summary>
        public bool EnableSoundEffects { get; set; } = true;

        /// <summary>
        /// 启用翻译
        /// </summary>
        public bool EnableTranslation { get; set; } = true;

        /// <summary>
        /// 显示积分排行榜
        /// </summary>
        public bool ShowScoreRanking { get; set; } = true;
    }
}
