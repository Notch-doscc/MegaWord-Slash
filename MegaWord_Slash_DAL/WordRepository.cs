using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public class WordRepository : IWordRepository
    {
        public async Task<Word> GetWordByIdAsync(int wordId)
        {
            string sql = @"
            SELECT WordID, BookID, English, Chinese, CreatedAt 
            FROM Words 
            WHERE WordID = @WordID";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@WordID", wordId)
            };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);

            if (dataTable.Rows.Count > 0)
            {
                return DataRowToWord(dataTable.Rows[0]);
            }
            return null;
        }

        public async Task<List<Word>> GetWordsByBookAsync(int bookId)
        {
            string sql = @"
            SELECT WordID, BookID, English, Chinese, CreatedAt 
            FROM Words 
            WHERE BookID = @BookID 
            ORDER BY WordID";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@BookID", bookId)
            };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);
            return DataTableToWords(dataTable);
        }

        public async Task<List<Word>> GetRandomWordsByBookAsync(int bookId, int count)
        {
            string sql = @"
            SELECT TOP (@Count) WordID, BookID, English, Chinese, CreatedAt 
            FROM Words 
            WHERE BookID = @BookID 
            ORDER BY NEWID()"; // 随机排序

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@BookID", bookId),
            new SqlParameter("@Count", count)
            };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);
            return DataTableToWords(dataTable);
        }

        public async Task<int> CreateWordAsync(Word word)
        {
            string sql = @"
            INSERT INTO Words (BookID, English, Chinese, CreatedAt)
            VALUES (@BookID, @English, @Chinese, GETDATE());
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@BookID", word.BookID),
            new SqlParameter("@English", word.English),
            new SqlParameter("@Chinese", word.Chinese ?? (object)DBNull.Value)
            };

            var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
            return Convert.ToInt32(result);
        }

        public async Task<bool> CreateWordsBatchAsync(List<Word> words)
        {
            if (words == null || words.Count == 0)
                return false;

            try
            {
                foreach (var word in words)
                {
                    await CreateWordAsync(word);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> UpdateWordAsync(Word word)
        {
            string sql = @"
            UPDATE Words 
            SET English = @English, 
                Chinese = @Chinese 
            WHERE WordID = @WordID";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@WordID", word.WordID),
            new SqlParameter("@English", word.English),
            new SqlParameter("@Chinese", word.Chinese ?? (object)DBNull.Value)
            };

            int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
            return result > 0;
        }

        public async Task<bool> DeleteWordAsync(int wordId)
        {
            try
            {

                // 1. 先删除 UserLearning 表中的相关记录
                string deleteUserLearningSql = "DELETE FROM UserLearning WHERE WordID = @WordID";
                var deleteParams = new SqlParameter[] { new SqlParameter("@WordID", wordId) };

                int deleteResult = await DBHelper.ExecuteNonQueryAsync(deleteUserLearningSql, deleteParams);

                // 2. 再删除 Words 表中的单词
                string sql = "DELETE FROM Words WHERE WordID = @WordID";
                var parameters = new SqlParameter[] { new SqlParameter("@WordID", wordId) };

                int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);

                return result > 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"删除单词异常: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteWordsByBookAsync(int bookId)
        {
            string sql = "DELETE FROM Words WHERE BookID = @BookID";
            var parameters = new SqlParameter[] { new SqlParameter("@BookID", bookId) };

            int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
            return result > 0;
        }


        public async Task<int> GetWordCountByBookAsync(int bookId)
        {
            string sql = "SELECT COUNT(*) FROM Words WHERE BookID = @BookID";
            var parameters = new SqlParameter[] { new SqlParameter("@BookID", bookId) };

            var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
            return Convert.ToInt32(result);
        }

        public async Task<List<WordItem>> SearchWordsAsync(int bookId, string searchText = null)
        {
            var words = new List<WordItem>();

            // 根据您的实际表结构构建查询（只有5个列）
            string sql = @"
    SELECT 
        WordID,
        BookID,
        English,
        Chinese,
        CreatedAt
    FROM Words 
    WHERE BookID = @BookID";

            var parameters = new List<SqlParameter>
    {
        new SqlParameter("@BookID", bookId)
    };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                sql += @" AND (English LIKE @SearchText OR Chinese LIKE @SearchText)";
                parameters.Add(new SqlParameter("@SearchText", $"%{searchText.Trim()}%"));
            }

            sql += " ORDER BY English";

            try
            {
                DataTable dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters.ToArray());

                int index = 1;
                foreach (DataRow row in dataTable.Rows)
                {
                    var word = new WordItem
                    {
                        WordID = Convert.ToInt32(row["WordID"]),
                        BookID = Convert.ToInt32(row["BookID"]),
                        English = row["English"].ToString(),
                        Chinese = row["Chinese"].ToString(),
                        Index = index++
                    };
                    words.Add(word);
                }

                return words;
            }
            catch (Exception ex)
            {
                throw new Exception($"搜索单词失败: {ex.Message}", ex);
            }
        }

        // 辅助方法
        private List<Word> DataTableToWords(DataTable dataTable)
        {
            var words = new List<Word>();
            foreach (DataRow row in dataTable.Rows)
            {
                words.Add(DataRowToWord(row));
            }
            return words;
        }

        private Word DataRowToWord(DataRow row)
        {
            return new Word
            {
                WordID = Convert.ToInt32(row["WordID"]),
                BookID = Convert.ToInt32(row["BookID"]),
                English = row["English"].ToString(),
                Chinese = row["Chinese"] == DBNull.Value ? string.Empty : row["Chinese"].ToString(),
                CreatedAt = Convert.ToDateTime(row["CreatedAt"])
            };
        }
    }
}
