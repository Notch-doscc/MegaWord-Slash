using MegaWord_Slash_DAL;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_BLL
{
    public class WordService
    {
        private readonly IWordRepository _wordRepository;

        public WordService(IWordRepository wordRepository)
        {
            _wordRepository = wordRepository;
        }

        /// <summary>
        /// 获取单词详情
        /// </summary>
        public async Task<Word> GetWordByIdAsync(int wordId)
        {
            try
            {
                var word = await _wordRepository.GetWordByIdAsync(wordId);
                if (word == null)
                {
                    throw new Exception("单词不存在");
                }
                return word;
            }
            catch (Exception ex)
            {
                throw new Exception($"获取单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取词库单词列表
        /// </summary>
        public async Task<List<Word>> GetWordsByBookAsync(int bookId)
        {
            try
            {
                return await _wordRepository.GetWordsByBookAsync(bookId);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取单词列表失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取随机单词
        /// </summary>
        public async Task<List<Word>> GetRandomWordsAsync(int bookId, int count)
        {
            try
            {
                if (count <= 0)
                {
                    throw new ArgumentException("单词数量必须大于0");
                }

                var wordCount = await _wordRepository.GetWordCountByBookAsync(bookId);
                if (wordCount < count)
                {
                    throw new Exception($"词库中只有{wordCount}个单词，无法获取{count}个");
                }

                return await _wordRepository.GetRandomWordsByBookAsync(bookId, count);
            }
            catch (Exception ex)
            {
                throw new Exception($"获取随机单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 创建新单词
        /// </summary>
        public async Task<int> CreateWordAsync(int bookId, string english, string chinese)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(english))
                {
                    throw new ArgumentException("英文单词不能为空");
                }

                if (string.IsNullOrWhiteSpace(chinese))
                {
                    throw new ArgumentException("中文释义不能为空");
                }

                var word = new Word
                {
                    BookID = bookId,
                    English = english.Trim(),
                    Chinese = chinese.Trim()
                };

                return await _wordRepository.CreateWordAsync(word);
            }
            catch (Exception ex)
            {
                throw new Exception($"创建单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 批量创建单词
        /// </summary>
        public async Task<bool> CreateWordsBatchAsync(int bookId, List<(string english, string chinese)> wordPairs)
        {
            try
            {
                if (wordPairs == null || wordPairs.Count == 0)
                {
                    throw new ArgumentException("单词列表不能为空");
                }

                var words = new List<Word>();
                foreach (var pair in wordPairs)
                {
                    if (string.IsNullOrWhiteSpace(pair.english) || string.IsNullOrWhiteSpace(pair.chinese))
                    {
                        continue; // 跳过无效单词
                    }

                    words.Add(new Word
                    {
                        BookID = bookId,
                        English = pair.english.Trim(),
                        Chinese = pair.chinese.Trim()
                    });
                }

                return await _wordRepository.CreateWordsBatchAsync(words);
            }
            catch (Exception ex)
            {
                throw new Exception($"批量创建单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新单词
        /// </summary>
        public async Task<bool> UpdateWordAsync(int wordId, string english, string chinese)
        {
            try
            {
                var existingWord = await _wordRepository.GetWordByIdAsync(wordId);
                if (existingWord == null)
                {
                    throw new Exception("单词不存在");
                }

                if (string.IsNullOrWhiteSpace(english))
                {
                    throw new ArgumentException("英文单词不能为空");
                }

                if (string.IsNullOrWhiteSpace(chinese))
                {
                    throw new ArgumentException("中文释义不能为空");
                }

                var updatedWord = new Word
                {
                    WordID = wordId,
                    BookID = existingWord.BookID,
                    English = english.Trim(),
                    Chinese = chinese.Trim(),
                    CreatedAt = existingWord.CreatedAt
                };

                return await _wordRepository.UpdateWordAsync(updatedWord);
            }
            catch (Exception ex)
            {
                throw new Exception($"更新单词失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 删除单词
        /// </summary>
        public async Task<bool> DeleteWordAsync(int wordId)
        {
            try
            {
                var word = await _wordRepository.GetWordByIdAsync(wordId);
                if (word == null)
                {
                    throw new Exception("单词不存在");
                }

                return await _wordRepository.DeleteWordAsync(wordId);
            }
            catch (Exception ex)
            {
                throw new Exception($"删除单词失败: {ex.Message}");
            }
        }


        /// <summary>
        /// 获取词库统计
        /// </summary>
        public async Task<WordStats> GetWordStatsAsync(int bookId)
        {
            try
            {
                var count = await _wordRepository.GetWordCountByBookAsync(bookId);
                return new WordStats { TotalWords = count, BookID = bookId };
            }
            catch (Exception ex)
            {
                throw new Exception($"获取统计信息失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 搜索词库中的单词
        /// </summary>
        /// <param name="bookId">词库ID（必须）</param>
        /// <param name="searchText">搜索文本（可选）</param>
        public async Task<WordSearchResult> SearchWordsAsync(int bookId, string searchText = null)
        {
            try
            {
                if (bookId <= 0)
                {
                    return new WordSearchResult
                    {
                        Success = false,
                        Message = "词库ID无效",
                        Words = new List<WordItem>(),
                        Count = 0
                    };
                }

                var words = await _wordRepository.SearchWordsAsync(bookId, searchText);

                return new WordSearchResult
                {
                    Success = true,
                    Message = words.Count > 0
                        ? $"找到 {words.Count} 个单词"
                        : searchText == null
                            ? "该词库暂无单词"
                            : "未找到匹配的单词",
                    Words = words,
                    Count = words.Count,
                    BookID = bookId,
                    SearchText = searchText
                };
            }
            catch (Exception ex)
            {
                return new WordSearchResult
                {
                    Success = false,
                    Message = $"搜索失败: {ex.Message}",
                    Words = new List<WordItem>(),
                    Count = 0,
                    BookID = bookId,
                    SearchText = searchText
                };
            }
        }
    }

    /// <summary>
    /// 单词统计信息
    /// </summary>
    public class WordStats
    {
        public int BookID { get; set; }
        public int TotalWords { get; set; }
    }
}
