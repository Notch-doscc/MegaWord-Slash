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
    public class UserLearningRepository : IUserLearningRepository
    {
        public async Task<int> UpdateUserMasteryAsync(int userId, int wordId, bool isCorrect)
        {
            string sql = "EXEC UpdateUserMastery @UserID, @WordID, @IsCorrect";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@WordID", wordId),
                new SqlParameter("@IsCorrect", isCorrect)
            };

            var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
            return Convert.ToInt32(result);
        }



        public async Task<List<ClientWord>> GetNewWordsAsync(int userId, int dailyGoal)
        {
            string sql = "EXEC GetNewWords @UserID, @DailyGoal";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@DailyGoal", dailyGoal)
            };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);
            return DataTableToClientWords(dataTable);
        }

        public async Task<List<ClientWord>> GetReviewWordsAsync(int userId, int reviewGoal)
        {
            string sql = "EXEC GetReviewWords @UserID, @ReviewGoal";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserID", userId),
                new SqlParameter("@ReviewGoal", reviewGoal)
            };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);
            return DataTableToClientWords(dataTable);
        }

        public async Task<List<ClientWord>> GetRandomWordsAsync(int count)
        {
            try
            {
                string sql = @"
                SELECT TOP (@Count) 
                    w.WordID, w.BookID, w.English, w.Chinese, w.Phonetic, w.PartOfSpeech, w.ExampleSentence
                FROM Words w
                ORDER BY NEWID()"; // 随机排序

                var parameters = new SqlParameter[]
                {
                new SqlParameter("@Count", count)
                };

                var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);
                return DataTableToClientWords(dataTable);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取随机单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 斩杀单词 - 将单词熟练度设置为指定值（默认100）
        /// </summary>
        public async Task<bool> SlayWordAsync(int userId, int wordId, int masteryLevel = 100)
        {
            try
            {
                string sql = "EXEC SlayWord @UserID, @WordID, @MasteryLevel";

                var parameters = new SqlParameter[]
                {
            new SqlParameter("@UserID", userId),
            new SqlParameter("@WordID", wordId),
            new SqlParameter("@MasteryLevel", masteryLevel)
                };

                var result = await DBHelper.ExecuteScalarAsync(sql, parameters);

                // 判断返回的字符串
                if (result == null)
                {
                    return false;
                }

                string resultString = result.ToString();
                return resultString.Equals("Success", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SlayWordAsync 异常: {ex.Message}");
                return false;
            }
        }


        // 辅助方法：DataTable转ClientWord列表
        private List<ClientWord> DataTableToClientWords(DataTable dataTable)
        {
            var words = new List<ClientWord>();

            foreach (DataRow row in dataTable.Rows)
            {
                words.Add(DataRowToClientWord(row));
            }

            return words;
        }

        // 辅助方法：DataRow转ClientWord
        private ClientWord DataRowToClientWord(DataRow row)
        {
            var word = new ClientWord
            {
                WordID = GetIntValue(row, "WordID"),
                DictionaryID = GetIntValue(row, "BookID"), // 存储过程返回BookID，映射到DictionaryID
                English = GetStringValue(row, "English"),
                Chinese = GetStringValue(row, "Chinese"),
                // 默认值
                RecordID = 0,
                UserID = 0,
                MasteryLevel = 0,
                LastReviewed = DateTime.MinValue
            };

            // 如果是复习单词，设置学习记录相关字段
            if (row.Table.Columns.Contains("MasteryLevel") && row["MasteryLevel"] != DBNull.Value)
            {
                word.MasteryLevel = Convert.ToInt32(row["MasteryLevel"]);
            }

            if (row.Table.Columns.Contains("LastReviewed") && row["LastReviewed"] != DBNull.Value)
            {
                word.LastReviewed = Convert.ToDateTime(row["LastReviewed"]);
            }

            return word;
        }

        private int GetIntValue(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? Convert.ToInt32(row[columnName])
                : 0;
        }

        private string GetStringValue(DataRow row, string columnName)
        {
            return row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
                ? row[columnName].ToString()
                : string.Empty;
        }



    }
}
