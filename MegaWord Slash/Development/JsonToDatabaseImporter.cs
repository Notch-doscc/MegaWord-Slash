using MegaWord_Slash.Development;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

public class JsonToDatabaseImporter
{
    private readonly string _connectionString;

    public JsonToDatabaseImporter(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task ImportWordsFromJson(string jsonFilePath, int bookId)
    {
        try
        {
            // 读取JSON文件
            string jsonContent = File.ReadAllText(jsonFilePath);
            var wordEntries = JsonSerializer.Deserialize<List<WordEntry>>(jsonContent);

            if (wordEntries == null || wordEntries.Count == 0)
            {
                Console.WriteLine("JSON文件为空");
                return;
            }

            Console.WriteLine($"找到 {wordEntries.Count} 个单词");

            // 单条插入
            int successCount = 0;
            foreach (var wordEntry in wordEntries)
            {
                if (await InsertWord(wordEntry, bookId))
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

    private async Task<bool> InsertWord(WordEntry wordEntry, int bookId)
    {
        const string sql = @"
            INSERT INTO Words (BookID, English, Chinese, CreatedAt)
            VALUES (@BookID, @English, @Chinese, GETDATE())";

        try
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@BookID", bookId);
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

public class BulkJsonImporter
{
    private readonly string _connectionString;

    public BulkJsonImporter(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task BulkImportWords(string jsonFilePath, int bookId)
    {
        try
        {
            // 读取JSON文件
            string jsonContent = File.ReadAllText(jsonFilePath);
            var wordEntries = JsonSerializer.Deserialize<List<WordEntry>>(jsonContent);

            if (wordEntries == null || wordEntries.Count == 0)
            {
                Console.WriteLine("JSON文件为空");
                return;
            }

            Console.WriteLine($"找到 {wordEntries.Count} 个单词，开始批量导入...");

            // 调用实际的批量插入方法
            int successCount = await BulkInsertWords(wordEntries, bookId);

            Console.WriteLine($"批量导入完成！成功导入 {successCount}/{wordEntries.Count} 个单词");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"批量导入失败: {ex.Message}");
        }
    }

    private async Task<int> BulkInsertWords(List<WordEntry> wordEntries, int bookId)
    {
        int successCount = 0;

        foreach (var wordEntry in wordEntries)
        {
            try
            {
                // TODO: 在这里实现您的批量插入逻辑
                bool success = await InsertWordToDatabase(wordEntry, bookId);
                if (success)
                    successCount++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"插入单词失败: {wordEntry.Word} - {ex.Message}");
            }
        }

        return successCount;
    }

    private async Task<bool> InsertWordToDatabase(WordEntry wordEntry, int bookId)
    {
        // TODO: 实现您的数据库插入逻辑
        // 这里是一个示例实现，您需要根据实际数据库结构修改

        const string sql = @"
        INSERT INTO Words (BookID, English, Chinese, CreatedAt)
        VALUES (@BookID, @English, @Chinese, GETDATE())";

        try
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                await connection.OpenAsync();

                using (var command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@BookID", bookId);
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
            Console.WriteLine($"数据库插入失败: {ex.Message}");
            return false;
        }
    }
}