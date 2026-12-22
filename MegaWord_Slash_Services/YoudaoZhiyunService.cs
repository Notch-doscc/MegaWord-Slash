using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace MegaWord_Slash_Services
{
    public class YoudaoZhiyunService
    {
        private readonly HttpClient _httpClient;
        private string _apiKey = "rRhcegbjGhuxvG4FZ7acpYYTRDCD7fxu"; // 预留API密钥位置
        private string _appKey = "012607c1bfd0f533"; // 预留应用ID位置
        private const string API_URL = "https://openapi.youdao.com/api";

        public YoudaoZhiyunService()
        {
            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(10);
        }

        /// <summary>
        /// 设置API密钥（使用前必须调用）
        /// </summary>
        public void SetApiKeys(string appKey, string apiKey)
        {
            _appKey = appKey;
            _apiKey = apiKey;
        }

        /// <summary>
        /// 智能翻译：自动检测语言
        /// </summary>
        public async Task<string> TranslateAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text;

            // 自动检测语言
            string from = ContainsChinese(text) ? "zh-CHS" : "EN";
            string to = ContainsChinese(text) ? "EN" : "zh-CHS";

            return await Translate(text, from, to);
        }

        /// <summary>
        /// 英译中
        /// </summary>
        public async Task<string> EnglishToChinese(string englishText)
        {
            return await Translate(englishText, "EN", "zh-CHS");
        }

        /// <summary>
        /// 中译英
        /// </summary>
        public async Task<string> ChineseToEnglish(string chineseText)
        {
            return await Translate(chineseText, "zh-CHS", "EN");
        }

        /// <summary>
        /// 核心翻译方法
        /// </summary>
        private async Task<string> Translate(string text, string from, string to)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text;

            // 检查API密钥是否设置
            if (_appKey == "YOUR_APP_KEY_HERE" || _apiKey == "YOUR_API_KEY_HERE")
            {
                return "Err. 请先调用 SetApiKeys() 设置API密钥";
            }

            try
            {
                // 生成签名
                string salt = DateTime.Now.Millisecond.ToString();
                string sign = GenerateSign(_appKey, text, salt, _apiKey);

                // 构建请求参数
                var parameters = new
                {
                    q = text,
                    from = from,
                    to = to,
                    appKey = _appKey,
                    salt = salt,
                    sign = sign
                };

                // 发送请求
                var content = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("q", parameters.q),
                    new KeyValuePair<string, string>("from", parameters.from),
                    new KeyValuePair<string, string>("to", parameters.to),
                    new KeyValuePair<string, string>("appKey", parameters.appKey),
                    new KeyValuePair<string, string>("salt", parameters.salt),
                    new KeyValuePair<string, string>("sign", parameters.sign)
                });

                var response = await _httpClient.PostAsync(API_URL, content);
                string responseText = await response.Content.ReadAsStringAsync();

                return ParseYoudaoResponse(responseText);
            }
            catch (Exception ex)
            {
                return $"翻译失败: {ex.Message}";
            }
        }

        /// <summary>
        /// 生成MD5签名（有道API要求）
        /// </summary>
        private string GenerateSign(string appKey, string text, string salt, string secretKey)
        {
            string input = appKey + text + salt + secretKey;
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(input));
                return BitConverter.ToString(hash).Replace("-", "").ToLower();
            }
        }

        /// <summary>
        /// 解析有道API响应
        /// </summary>
        private string ParseYoudaoResponse(string json)
        {
            try
            {
                // 简单解析，实际使用时建议用JsonDocument或Newtonsoft.Json
                if (json.Contains("\"errorCode\":\"0\""))
                {
                    int start = json.IndexOf("\"translation\":[\"") + 16;
                    int end = json.IndexOf("\"]", start);
                    if (start > 16 && end > start)
                    {
                        return CleanTextWithRegex(json.Substring(start, end - start));
                    }
                }
                else if (json.Contains("errorCode"))
                {
                    return "Err. API调用失败，请检查密钥和网络";
                }
                return "Err. 解析响应失败";
            }
            catch
            {
                return "Err. 响应解析异常";
            }
        }

        /// <summary>
        /// 检测是否包含中文
        /// </summary>
        private bool ContainsChinese(string text)
        {
            foreach (char c in text)
            {
                if (c >= 0x4e00 && c <= 0x9fbb)
                    return true;
            }
            return false;
        }



        public static string CleanTextWithRegex(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            // 匹配连续的非字母、数字、汉字的字符，替换为单个空格
            string pattern = @"[^a-zA-Z0-9\u4e00-\u9fbb\s]+";
            string result = Regex.Replace(input, pattern, " ");

            // 去除多余空格
            result = Regex.Replace(result, @"\s+", " ").Trim();

            // 如果第一个字符是空格，删除它
            if (result.Length > 0 && result[0] == ' ')
            {
                result = result.Substring(1);
            }

            return result;
        }
    }
}