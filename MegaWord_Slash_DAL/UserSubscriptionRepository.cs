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
    public class UserSubscriptionRepository : IUserSubscriptionRepository
    {
        public async Task<int> CreateSubscriptionAsync(UserSubscriptions subscription)
        {
            // 检查是否已存在订阅
            string checkSql = @"
            SELECT SubscriptionID FROM UserSubscriptions 
            WHERE UserID = @UserID AND BookID = @BookID";

            var checkParams = new SqlParameter[]
            {
            new SqlParameter("@UserID", subscription.UserID),
            new SqlParameter("@BookID", subscription.BookID)
            };

            var existing = await DBHelper.ExecuteScalarAsync(checkSql, checkParams);
            if (existing != null)
            {
                throw new InvalidOperationException("用户已订阅该词库");
            }

            // 创建新订阅
            string sql = @"
            INSERT INTO UserSubscriptions (UserID, BookID, IsActive, CreatedAt)
            VALUES (@UserID, @BookID, @IsActive, GETDATE());
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@UserID", subscription.UserID),
            new SqlParameter("@BookID", subscription.BookID),
            new SqlParameter("@IsActive", subscription.IsActive)
            };

            var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
            return Convert.ToInt32(result);
        }

        public async Task<bool> UpdateSubscriptionStatusAsync(int subscriptionId, bool isActive)
        {
            string sql = @"
            UPDATE UserSubscriptions 
            SET IsActive = @IsActive 
            WHERE SubscriptionID = @SubscriptionID";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@SubscriptionID", subscriptionId),
            new SqlParameter("@IsActive", isActive)
            };

            int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
            return result > 0;
        }

        public async Task<bool> DeleteSubscriptionAsync(int subscriptionId)
        {
            string sql = "DELETE FROM UserSubscriptions WHERE SubscriptionID = @SubscriptionID";
            var parameters = new SqlParameter[] { new SqlParameter("@SubscriptionID", subscriptionId) };

            int result = await DBHelper.ExecuteNonQueryAsync(sql, parameters);
            return result > 0;
        }

        public async Task<List<UserSubscriptions>> GetUserSubscriptionsAsync(int userId)
        {
            string sql = @"
            SELECT SubscriptionID, UserID, BookID, IsActive, CreatedAt 
            FROM UserSubscriptions 
            WHERE UserID = @UserID 
            ORDER BY CreatedAt DESC";

            var parameters = new SqlParameter[] { new SqlParameter("@UserID", userId) };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);
            return DataTableToSubscriptions(dataTable);
        }

        public async Task<bool> IsSubscribedAsync(int userId, int bookId)
        {
            string sql = @"
            SELECT COUNT(*) FROM UserSubscriptions 
            WHERE UserID = @UserID AND BookID = @BookID AND IsActive = 1";

            var parameters = new SqlParameter[]
            {
            new SqlParameter("@UserID", userId),
            new SqlParameter("@BookID", bookId)
            };

            var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
            return Convert.ToInt32(result) > 0;
        }

        public async Task<UserSubscriptions> GetSubscriptionByIdAsync(int subscriptionId)
        {
            string sql = @"
            SELECT SubscriptionID, UserID, BookID, IsActive, CreatedAt 
            FROM UserSubscriptions 
            WHERE SubscriptionID = @SubscriptionID";

            var parameters = new SqlParameter[] { new SqlParameter("@SubscriptionID", subscriptionId) };

            var dataTable = await DBHelper.ExecuteQueryAsync(sql, parameters);

            if (dataTable.Rows.Count > 0)
            {
                return DataRowToSubscription(dataTable.Rows[0]);
            }
            return null;
        }

        public async Task<int> GetActiveSubscriptionCountAsync(int userId)
        {
            string sql = "SELECT COUNT(*) FROM UserSubscriptions WHERE UserID = @UserID AND IsActive = 1";
            var parameters = new SqlParameter[] { new SqlParameter("@UserID", userId) };

            var result = await DBHelper.ExecuteScalarAsync(sql, parameters);
            return Convert.ToInt32(result);
        }

        // 辅助方法
        private List<UserSubscriptions> DataTableToSubscriptions(DataTable dataTable)
        {
            var subscriptions = new List<UserSubscriptions>();
            foreach (DataRow row in dataTable.Rows)
            {
                subscriptions.Add(DataRowToSubscription(row));
            }
            return subscriptions;
        }

        private UserSubscriptions DataRowToSubscription(DataRow row)
        {
            return new UserSubscriptions
            {
                SubscriptionID = Convert.ToInt32(row["SubscriptionID"]),
                UserID = Convert.ToInt32(row["UserID"]),
                BookID = Convert.ToInt32(row["BookID"]),
                IsActive = Convert.ToBoolean(row["IsActive"]),
                CreatedAt = Convert.ToDateTime(row["CreatedAt"])
            };
        }
    }
}
