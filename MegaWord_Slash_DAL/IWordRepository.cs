using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_DAL
{
    public interface IWordRepository
    {
        /// <summary>
        /// 根据ID获取单词
        /// </summary>
        Task<Word> GetWordByIdAsync(int wordId);

        /// <summary>
        /// 获取词库中的所有单词
        /// </summary>
        Task<List<Word>> GetWordsByBookAsync(int bookId);

        /// <summary>
        /// 获取词库中的随机单词
        /// </summary>
        Task<List<Word>> GetRandomWordsByBookAsync(int bookId, int count);

        /// <summary>
        /// 创建新单词
        /// </summary>
        Task<int> CreateWordAsync(Word word);

        /// <summary>
        /// 批量创建单词
        /// </summary>
        Task<bool> CreateWordsBatchAsync(List<Word> words);

        /// <summary>
        /// 更新单词
        /// </summary>
        Task<bool> UpdateWordAsync(Word word);

        /// <summary>
        /// 删除单词
        /// </summary>
        Task<bool> DeleteWordAsync(int wordId);

        /// <summary>
        /// 删除词库中的所有单词
        /// </summary>
        Task<bool> DeleteWordsByBookAsync(int bookId);


        /// <summary>
        /// 获取词库单词数量
        /// </summary>
        Task<int> GetWordCountByBookAsync(int bookId);


        /// <summary>
        /// 列出词库内单词结果
        /// </summary>
        Task<List<WordItem>> SearchWordsAsync(int bookId, string searchText = null);
    }
}
