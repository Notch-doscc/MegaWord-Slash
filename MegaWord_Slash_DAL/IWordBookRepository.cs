using MegaWord_Slash_Model;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public interface IWordBookRepository
    {
        /// <summary>
        /// 获取词库列表（包含订阅状态）
        /// </summary>
        /// <param name="userId">当前用户ID（用于过滤自己的词库和查询订阅状态）</param>
        /// <param name="isPublicOnly">是否只获取公开词库</param>
        Task<List<WordBook>> GetWordBooksAsync(int? userId = null, bool isPublicOnly = true);

        /// <summary>
        /// 添加词库
        /// </summary>
        Task<int> AddWordBookAsync(WordBook wordBook);

        /// <summary>
        /// 更新词库
        /// </summary>
        Task<bool> UpdateWordBookAsync(WordBook wordBook);
    }
}