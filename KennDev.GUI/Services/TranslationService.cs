using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

namespace KennDev.VideoTools.Services
{
    /// <summary>
    /// 🌐 Translation Service - Dịch thuật MIỄN PHÍ 100%
    /// Sử dụng Google Translate (không cần API key)
    /// </summary>
    public class TranslationService
    {
        private readonly HttpClient _httpClient;

        public event EventHandler<string>? LogMessage;

        public TranslationService()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            _httpClient.DefaultRequestHeaders.Add("User-Agent", 
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        }

        #region 🔤 GOOGLE TRANSLATE (FREE)

        /// <summary>
        /// Dịch văn bản sử dụng Google Translate (Miễn phí, không giới hạn)
        /// </summary>
        public async Task<string> TranslateAsync(string text, string targetLang = "vi", string sourceLang = "auto")
        {
            if (string.IsNullOrWhiteSpace(text))
                return text;

            LogMessage?.Invoke(this, $"[Translate] 🔄 Đang dịch {sourceLang} → {targetLang}...");

            try
            {
                // Google Translate free API endpoint
                // Chia nhỏ text nếu quá dài (giới hạn ~5000 ký tự)
                if (text.Length > 4500)
                {
                    return await TranslateLongTextAsync(text, targetLang, sourceLang);
                }

                var encodedText = HttpUtility.UrlEncode(text);
                var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl={sourceLang}&tl={targetLang}&dt=t&q={encodedText}";

                var response = await _httpClient.GetStringAsync(url);
                
                // Response format: [[["translated text","original text",null,null,10]],null,"zh"]
                var result = ParseGoogleTranslateResponse(response);

                LogMessage?.Invoke(this, $"[Translate] ✓ Dịch xong ({text.Length} → {result.Length} ký tự)");
                return result;
            }
            catch (Exception ex)
            {
                LogMessage?.Invoke(this, $"[Translate] ❌ Lỗi: {ex.Message}");
                
                // Fallback: thử method khác
                return await TranslateFallbackAsync(text, targetLang, sourceLang);
            }
        }

        /// <summary>
        /// Dịch văn bản dài (chia nhỏ)
        /// </summary>
        private async Task<string> TranslateLongTextAsync(string text, string targetLang, string sourceLang)
        {
            LogMessage?.Invoke(this, $"[Translate] 📝 Văn bản dài ({text.Length} ký tự), đang chia nhỏ...");

            var sentences = SplitIntoChunks(text, 4000);
            var translatedParts = new List<string>();

            foreach (var sentence in sentences)
            {
                var translated = await TranslateAsync(sentence, targetLang, sourceLang);
                translatedParts.Add(translated);
                
                // Delay nhẹ để tránh rate limit
                await Task.Delay(100);
            }

            return string.Join(" ", translatedParts);
        }

        /// <summary>
        /// Fallback method nếu Google Translate chính bị block
        /// </summary>
        private async Task<string> TranslateFallbackAsync(string text, string targetLang, string sourceLang)
        {
            LogMessage?.Invoke(this, "[Translate] 🔄 Thử phương pháp dự phòng...");

            try
            {
                // Alternative endpoint
                var encodedText = HttpUtility.UrlEncode(text);
                var url = $"https://clients5.google.com/translate_a/t?client=dict-chrome-ex&sl={sourceLang}&tl={targetLang}&q={encodedText}";

                var response = await _httpClient.GetStringAsync(url);
                
                // Different response format
                if (response.StartsWith("["))
                {
                    var json = JsonDocument.Parse(response);
                    if (json.RootElement.ValueKind == JsonValueKind.Array && json.RootElement.GetArrayLength() > 0)
                    {
                        var firstElement = json.RootElement[0];
                        if (firstElement.ValueKind == JsonValueKind.String)
                            return firstElement.GetString() ?? text;
                        if (firstElement.ValueKind == JsonValueKind.Array && firstElement.GetArrayLength() > 0)
                            return firstElement[0].GetString() ?? text;
                    }
                }

                return text;
            }
            catch
            {
                LogMessage?.Invoke(this, "[Translate] ⚠️ Tất cả phương pháp dịch đều thất bại");
                return text;
            }
        }

        private string ParseGoogleTranslateResponse(string response)
        {
            try
            {
                var json = JsonDocument.Parse(response);
                var result = new StringBuilder();

                // Navigate: [0] = array of translated sentences
                if (json.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var sentences = json.RootElement[0];
                    if (sentences.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var sentence in sentences.EnumerateArray())
                        {
                            if (sentence.ValueKind == JsonValueKind.Array && sentence.GetArrayLength() > 0)
                            {
                                var translatedText = sentence[0].GetString();
                                if (!string.IsNullOrEmpty(translatedText))
                                    result.Append(translatedText);
                            }
                        }
                    }
                }

                return result.ToString();
            }
            catch
            {
                // Regex fallback
                var matches = Regex.Matches(response, "\"([^\"]+)\"");
                if (matches.Count > 0)
                    return matches[0].Groups[1].Value;
                
                return response;
            }
        }

        #endregion

        #region 🎯 SMART TRANSLATION (Cho Video Script)

        /// <summary>
        /// Dịch thông minh cho script video - giữ nguyên format
        /// </summary>
        public async Task<List<TranslatedSegment>> TranslateSegmentsAsync(
            List<TranscriptionSegment> segments, 
            string targetLang = "vi")
        {
            var results = new List<TranslatedSegment>();
            LogMessage?.Invoke(this, $"[Translate] 🎬 Đang dịch {segments.Count} đoạn...");

            // Gộp text để dịch một lần (nhanh hơn)
            var allText = string.Join("\n|||SPLIT|||\n", segments.ConvertAll(s => s.Text));
            var translated = await TranslateAsync(allText, targetLang);

            var translatedParts = translated.Split(new[] { "|||SPLIT|||", "||| SPLIT |||", "|||CHIA|||" }, StringSplitOptions.None);

            for (int i = 0; i < segments.Count; i++)
            {
                var originalSegment = segments[i];
                var translatedText = i < translatedParts.Length 
                    ? translatedParts[i].Trim() 
                    : originalSegment.Text;

                results.Add(new TranslatedSegment
                {
                    Start = originalSegment.Start,
                    End = originalSegment.End,
                    OriginalText = originalSegment.Text,
                    TranslatedText = translatedText
                });
            }

            LogMessage?.Invoke(this, $"[Translate] ✓ Đã dịch xong {results.Count} đoạn");
            return results;
        }

        /// <summary>
        /// Dịch và viết lại script cho hấp dẫn hơn
        /// </summary>
        public async Task<string> TranslateAndRewriteAsync(string text, string targetLang = "vi", RewriteStyle style = RewriteStyle.Normal)
        {
            // Bước 1: Dịch
            var translated = await TranslateAsync(text, targetLang);

            // Bước 2: Hậu xử lý (làm mượt văn bản)
            translated = PostProcessVietnamese(translated);

            return translated;
        }

        private string PostProcessVietnamese(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // Sửa lỗi dịch phổ biến
            var fixes = new Dictionary<string, string>
            {
                { "bạn bè", "các bạn" },
                { "đồ gia dụng", "đồ dùng gia đình" },
                { "rất là", "cực kỳ" },
                { "thực sự là", "thật sự" },
                { "có thể nói là", "" },
                { "một loại", "" },
                { "này này", "này" },
                // Thêm hook
            };

            foreach (var fix in fixes)
            {
                text = text.Replace(fix.Key, fix.Value);
            }

            // Xóa khoảng trắng thừa
            text = Regex.Replace(text, @"\s+", " ").Trim();

            return text;
        }

        #endregion

        #region 🔍 LANGUAGE DETECTION

        /// <summary>
        /// Phát hiện ngôn ngữ của văn bản
        /// </summary>
        public async Task<string> DetectLanguageAsync(string text)
        {
            try
            {
                var sample = text.Length > 200 ? text.Substring(0, 200) : text;
                var encodedText = HttpUtility.UrlEncode(sample);
                var url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=en&dt=t&q={encodedText}";

                var response = await _httpClient.GetStringAsync(url);
                var json = JsonDocument.Parse(response);

                // Detected language is usually at index [2]
                if (json.RootElement.ValueKind == JsonValueKind.Array && json.RootElement.GetArrayLength() > 2)
                {
                    var detected = json.RootElement[2].GetString();
                    return detected ?? "unknown";
                }
            }
            catch { }

            // Fallback: Detect by character range
            if (Regex.IsMatch(text, @"[\u4e00-\u9fff]"))
                return "zh"; // Chinese
            if (Regex.IsMatch(text, @"[\u3040-\u309f\u30a0-\u30ff]"))
                return "ja"; // Japanese
            if (Regex.IsMatch(text, @"[\uac00-\ud7af]"))
                return "ko"; // Korean
            if (Regex.IsMatch(text, @"[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]", RegexOptions.IgnoreCase))
                return "vi"; // Vietnamese

            return "en"; // Default English
        }

        #endregion

        #region 🛠️ HELPERS

        private List<string> SplitIntoChunks(string text, int maxLength)
        {
            var chunks = new List<string>();
            
            // Ưu tiên split theo câu
            var sentences = Regex.Split(text, @"(?<=[.!?。！？])\s+");
            var currentChunk = new StringBuilder();

            foreach (var sentence in sentences)
            {
                if (currentChunk.Length + sentence.Length > maxLength)
                {
                    if (currentChunk.Length > 0)
                    {
                        chunks.Add(currentChunk.ToString().Trim());
                        currentChunk.Clear();
                    }

                    // Nếu một câu quá dài, split theo từ
                    if (sentence.Length > maxLength)
                    {
                        var words = sentence.Split(' ');
                        foreach (var word in words)
                        {
                            if (currentChunk.Length + word.Length > maxLength)
                            {
                                chunks.Add(currentChunk.ToString().Trim());
                                currentChunk.Clear();
                            }
                            currentChunk.Append(word + " ");
                        }
                    }
                    else
                    {
                        currentChunk.Append(sentence + " ");
                    }
                }
                else
                {
                    currentChunk.Append(sentence + " ");
                }
            }

            if (currentChunk.Length > 0)
                chunks.Add(currentChunk.ToString().Trim());

            return chunks;
        }

        #endregion
    }

    #region 📦 TRANSLATION MODELS

    public class TranslatedSegment
    {
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
        public string OriginalText { get; set; } = "";
        public string TranslatedText { get; set; } = "";
    }

    // Note: TranscriptionSegment is defined in AIService.cs, reuse that class

    public enum RewriteStyle
    {
        Normal,      // Dịch bình thường
        Casual,      // Văn nói, Gen Z
        Professional, // Chuyên nghiệp
        Humorous,    // Hài hước
        Sales        // Bán hàng, CTA mạnh
    }

    #endregion
}
