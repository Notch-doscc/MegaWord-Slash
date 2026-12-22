using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public class WordBookRepository : IWordBookRepository
    {
        public async Task<List<WordBook>> GetWordBooksAsync(int? userId = null, bool isPublicOnly = true)
        {
            var wordBooks = new List<WordBook>();

            string sql = @"
            SELECT 
                wb.BookID,
                wb.BookName,
                wb.Description,
                wb.IsPublic,
                wb.CreatedBy,
                wb.CreatedAt,
                ISNULL(u.UserName, '系统') as CreatedByName,
                CASE 
                    WHEN @UserID IS NOT NULL AND us.UserID = @UserID THEN us.IsActive
                    ELSE 0 
                END as IsActive
            FROM WordBooks wb
            LEFT JOIN Users u ON wb.CreatedBy = u.UserID
            LEFT JOIN UserSubscriptions us ON wb.BookID = us.BookID AND us.UserID = @UserID
            WHERE 1 = 1";

            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@UserID", userId ?? (object)DBNull.Value)
            };

            // 如果指定了用户ID，排除该用户的词库
            if (userId.HasValue && userId > 0)
            {
                sql += " AND wb.CreatedBy != @UserID";
            }

            // 如果只获取公开词库
            if (isPublicOnly)
            {
                sql += " AND wb.IsPublic = 1";
            }

            sql += " ORDER BY wb.CreatedAt DESC";

            try
            {
                // 使用DBHelper执行查询
                DataTable dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters.ToArray());

                foreach (DataRow row in dataTable.Rows)
                {
                    var wordBook = new WordBook
                    {
                        BookID = Convert.ToInt32(row["BookID"]),
                        BookName = row["BookName"].ToString(),
                        Description = row["Description"] == DBNull.Value ? string.Empty : row["Description"].ToString(),
                        IsPublic = Convert.ToBoolean(row["IsPublic"]),
                        CreatedBy = Convert.ToInt32(row["CreatedBy"]),
                        CreatedAt = Convert.ToDateTime(row["CreatedAt"]),
                        CreatedByName = row["CreatedByName"].ToString(),
                        IsActive = Convert.ToBoolean(row["IsActive"])
                    };
                    wordBooks.Add(wordBook);
                }

                return wordBooks;
            }
            catch (Exception ex)
            {
                throw new Exception($"获取词库列表失败: {ex.Message}", ex);
            }
        }

        public async Task<int> AddWordBookAsync(WordBook wordBook)
        {
            string sql = @"
            INSERT INTO WordBooks (BookName, Description, IsPublic, CreatedBy, CreatedAt)
            OUTPUT INSERTED.BookID
            VALUES (@BookName, @Description, @IsPublic, @CreatedBy, @CreatedAt)";

            var parameters = new[]
            {
                new SqlParameter("@BookName", wordBook.BookName),
                new SqlParameter("@Description", wordBook.Description ?? (object)DBNull.Value),
                new SqlParameter("@IsPublic", wordBook.IsPublic),
                new SqlParameter("@CreatedBy", wordBook.CreatedBy),
                new SqlParameter("@CreatedAt", DateTime.Now)
            };

            try
            {
                // 使用DBHelper执行插入操作
                var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
                return Convert.ToInt32(result);
            }
            catch (Exception ex)
            {
                throw new Exception($"添加词库失败: {ex.Message}", ex);
            }
        }

        public async Task<bool> UpdateWordBookAsync(WordBook wordBook)
        {
            string sql = @"
            UPDATE WordBooks 
            SET BookName = @BookName, 
                Description = @Description, 
                IsPublic = @IsPublic
            WHERE BookID = @BookID AND CreatedBy = @CreatedBy";

            var parameters = new[]
            {
                new SqlParameter("@BookID", wordBook.BookID),
                new SqlParameter("@BookName", wordBook.BookName),
                new SqlParameter("@Description", wordBook.Description ?? (object)DBNull.Value),
                new SqlParameter("@IsPublic", wordBook.IsPublic),
                new SqlParameter("@CreatedBy", wordBook.CreatedBy)
            };

            try
            {
                // 使用DBHelper执行更新操作
                int rowsAffected = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
                return rowsAffected > 0;
            }
            catch (Exception ex)
            {
                throw new Exception($"更新词库失败: {ex.Message}", ex);
            }
        }
    }
}