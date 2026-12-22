using MegaWord_Slash_DAL;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MegaWord_Slash_BLL
{
    public class WordBookService
    {
        private readonly IWordBookRepository _wordBookRepository;

        public WordBookService(IWordBookRepository wordBookRepository)
        {
            _wordBookRepository = wordBookRepository;
        }

        /// <summary>
        /// 获取词库列表（包含订阅状态）
        /// </summary>
        /// <param name="userId">当前用户ID（排除该用户的词库，并查询订阅状态）</param>
        /// <param name="isPublicOnly">是否只获取公开词库</param>
        public async Task<List<WordBook>> GetWordBooksAsync(int? userId = null, bool isPublicOnly = true)
        {
            try
            {
                return await _wordBookRepository.GetWordBooksAsync(userId, isPublicOnly);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取词库列表失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 添加词库
        /// </summary>
        public async Task<int> AddWordBookAsync(string bookName, string description, bool isPublic, int createdBy)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(bookName))
                {
                    throw new ArgumentException("词库名称不能为空");
                }

                var wordBook = new WordBook
                {
                    BookName = bookName.Trim(),
                    Description = description?.Trim() ?? string.Empty,
                    IsPublic = isPublic,
                    CreatedBy = createdBy
                };

                return await _wordBookRepository.AddWordBookAsync(wordBook);
            }
            catch (Exception ex)
            {
                throw new Exception($"创建词库失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新词库
        /// </summary>
        public async Task<bool> UpdateWordBookAsync(int bookId, string bookName, string description, bool isPublic, int currentUserId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(bookName))
                {
                    throw new ArgumentException("词库名称不能为空");
                }

                var wordBook = new WordBook
                {
                    BookID = bookId,
                    BookName = bookName.Trim(),
                    Description = description?.Trim() ?? string.Empty,
                    IsPublic = isPublic,
                    CreatedBy = currentUserId
                };

                return await _wordBookRepository.UpdateWordBookAsync(wordBook);
            }
            catch (Exception ex)
            {
                throw new Exception($"更新词库失败: {ex.Message}");
            }
        }
    }
}