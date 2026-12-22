using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash.Development
{
    using System;
    using System.Data.SqlClient;
    using System.IO;
    using System.Text.Json;
    using System.Threading.Tasks;

    public class JsonImporter
    {
        private readonly string _connectionString;

        public JsonImporter(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task ImportWords(string jsonFilePath)
        {
            try
            {
                // 使用同步方法读取文件
                string jsonContent = File.ReadAllText(jsonFilePath);
                var wordEntries = JsonSerializer.Deserialize<List<WordEntry>>(jsonContent);

                if (wordEntries == null || wordEntries.Count == 0)
                {
                    Console.WriteLine("JSON文件为空");
                    return;
                }

                Console.WriteLine($"找到 {wordEntries.Count} 个单词");

                // 异步插入数据库
                int successCount = 0;
                foreach (var wordEntry in wordEntries)
                {
                    if (await InsertWord(wordEntry))
                    {
                        successCount++;
                    }
                }

                Console.WriteLine($"导入完成！成功: {successCount}/{wordEntries.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"导入失败: {ex.Message}");
            }
        }

        private async Task<bool> InsertWord(WordEntry wordEntry)
        {
            const string sql = @"
            INSERT INTO Words (BookID, English, Chinese, CreatedAt)
            VALUES (1, @English, @Chinese, GETDATE())";

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    await connection.OpenAsync();

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@English", wordEntry.Word ?? "");

                        // 构建Chinese字段：type.中文
                        string chinese = "";
                        if (wordEntry.Translations?.Count > 0)
                        {
                            var translation = wordEntry.Translations[0];
                            chinese = $"{translation.Type}.{translation.TranslationText}";
                        }

                        command.Parameters.AddWithValue("@Chinese", chinese);

                        int result = await command.ExecuteNonQueryAsync();
                        return result > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"插入失败: {wordEntry.Word} - {ex.Message}");
                return false;
            }
        }
    }
}
