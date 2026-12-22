using MegaWord_Slash_DAL;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_BLL
{
    public class UserSubscriptionService
    {
        private readonly IUserSubscriptionRepository _subscriptionRepository;

        public UserSubscriptionService(IUserSubscriptionRepository subscriptionRepository)
        {
            _subscriptionRepository = subscriptionRepository;
        }

        /// <summary>
        /// 创建订阅
        /// </summary>
        public async Task<int> CreateSubscriptionAsync(int userId, int bookId, bool isActive = true)
        {
            try
            {
                // 检查是否已订阅
                bool alreadySubscribed = await _subscriptionRepository.IsSubscribedAsync(userId, bookId);
                if (alreadySubscribed)
                {
                    throw new InvalidOperationException("您已订阅该词库");
                }

                var subscription = new UserSubscriptions
                {
                    UserID = userId,
                    BookID = bookId,
                    IsActive = isActive
                };

                return await _subscriptionRepository.CreateSubscriptionAsync(subscription);
            }
            catch (Exception ex)
            {
                throw new Exception($"创建订阅失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新订阅状态
        /// </summary>
        public async Task<bool> UpdateSubscriptionStatusAsync(int subscriptionId, bool isActive)
        {
            try
            {
                var subscription = await _subscriptionRepository.GetSubscriptionByIdAsync(subscriptionId);
                if (subscription == null)
                {
                    throw new Exception("订阅记录不存在");
                }

                return await _subscriptionRepository.UpdateSubscriptionStatusAsync(subscriptionId, isActive);
            }
            catch (Exception ex)
            {
                throw new Exception($"更新订阅状态失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 删除订阅
        /// </summary>
        public async Task<bool> DeleteSubscriptionAsync(int subscriptionId)
        {
            try
            {
                var subscription = await _subscriptionRepository.GetSubscriptionByIdAsync(subscriptionId);
                if (subscription == null)
                {
                    throw new Exception("订阅记录不存在");
                }

                return await _subscriptionRepository.DeleteSubscriptionAsync(subscriptionId);
            }
            catch (Exception ex)
            {
                throw new Exception($"删除订阅失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查订阅状态
        /// </summary>
        public async Task<bool> CheckSubscriptionStatusAsync(int userId, int bookId)
        {
            try
            {
                return await _subscriptionRepository.IsSubscribedAsync(userId, bookId);
            }
            catch (Exception ex)
            {
                throw new Exception($"检查订阅状态失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 订阅或取消订阅
        /// </summary>
        public async Task<SubscriptionResult> SubscribeOrUnsubscribeAsync(int userId, int bookId)
        {
            try
            {
                // 检查是否已订阅
                var subscriptions = await _subscriptionRepository.GetUserSubscriptionsAsync(userId);
                var existingSubscription = subscriptions.Find(s => s.BookID == bookId);

                if (existingSubscription != null)
                {
                    // 已存在订阅，切换状态
                    bool newStatus = !existingSubscription.IsActive;
                    bool success = await _subscriptionRepository.UpdateSubscriptionStatusAsync(
                        existingSubscription.SubscriptionID, newStatus);

                    return new SubscriptionResult
                    {
                        Success = success,
                        IsSubscribed = newStatus,
                        SubscriptionId = existingSubscription.SubscriptionID,
                        Action = newStatus ? "订阅" : "取消订阅"
                    };
                }
                else
                {
                    // 创建新订阅
                    int subscriptionId = await _subscriptionRepository.CreateSubscriptionAsync(
                        new UserSubscriptions
                        {
                            UserID = userId,
                            BookID = bookId,
                            IsActive = true
                        });

                    return new SubscriptionResult
                    {
                        Success = subscriptionId > 0,
                        IsSubscribed = true,
                        SubscriptionId = subscriptionId,
                        Action = "订阅"
                    };
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"操作订阅失败: {ex.Message}");
            }
        }

    }

    /// <summary>
    /// 订阅操作结果
    /// </summary>
    public class SubscriptionResult
    {
        public bool Success { get; set; }
        public bool IsSubscribed { get; set; }
        public int SubscriptionId { get; set; }
        public string Action { get; set; }
    }
}
