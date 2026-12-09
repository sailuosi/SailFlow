using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace sailflow.hub.Localize
{
    /// <summary>
    /// 语言缓存帮助类
    /// </summary>
    public class LanguageKeyCachedHelper
    {
        private static MemoryCache _languageCache = null;
        static LanguageKeyCachedHelper()
        {
            var cacheOptions = new MemoryCacheOptions();
            //cacheOptions.ExpirationScanFrequency = TimeSpan.FromSeconds(300);
            cacheOptions.ExpirationScanFrequency = TimeSpan.FromDays(1);
            _languageCache = new MemoryCache(cacheOptions);
        }

        /// <summary>
        /// 设置当前语言
        /// </summary>
        /// <param name="lang"></param>
        internal static void SetLang(LangTypeEnum lang)
        {
            _languageCache.Set<LangTypeEnum>("LANG", lang);
        }

        /// <summary>
        /// 是否已显式设置语言（<c>UseLang</c> / <c>SetLang</c> / <c>SetDefault</c>）。
        /// </summary>
        internal static bool IsLangConfigured()
        {
            return _languageCache.TryGetValue("LANG", out LangTypeEnum lang)
                && lang != LangTypeEnum.none;
        }

        /// <summary>
        /// 获取当前语言；未配置时回落 en（应先经 SetDefault / UseLang）。
        /// </summary>
        /// <returns></returns>
        internal static LangTypeEnum GetLang()
        {
            if (_languageCache.TryGetValue("LANG", out LangTypeEnum lang)
                && lang != LangTypeEnum.none)
            {
                return lang;
            }

            return LangTypeEnum.en;
        }
    }
}
