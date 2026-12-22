using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public interface IUserSubscriptionRepository
    {
        /// <summary>
        /// 创建订阅
        /// </summary>
        Task<int> CreateSubscriptionAsync(UserSubscriptions subscription);

        /// <summary>
        /// 更新订阅状态
        /// </summary>
        Task<bool> UpdateSubscriptionStatusAsync(int subscriptionId, bool isActive);

        /// <summary>
        /// 删除订阅
        /// </summary>
        Task<bool> DeleteSubscriptionAsync(int subscriptionId);

        /// <summary>
        /// 获取用户订阅
        /// </summary>
        Task<List<UserSubscriptions>> GetUserSubscriptionsAsync(int userId);

        /// <summary>
        /// 检查是否已订阅
        /// </summary>
        Task<bool> IsSubscribedAsync(int userId, int bookId);

        /// <summary>
        /// 获取订阅详情
        /// </summary>
        Task<UserSubscriptions> GetSubscriptionByIdAsync(int subscriptionId);

        /// <summary>
        /// 获取用户活跃订阅数量
        /// </summary>
        Task<int> GetActiveSubscriptionCountAsync(int userId);
    }
}
