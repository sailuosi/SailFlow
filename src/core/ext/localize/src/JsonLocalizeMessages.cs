using System;

namespace sailflow.hub.Localize
{
    /// <summary>
    /// 嵌入资源 JSON 文案实现（<see cref="ILocalizeMessages"/>）。
    /// </summary>
    public sealed class JsonLocalizeMessages : ILocalizeMessages
    {
        /// <inheritdoc />
        public string GetEngineMessage(string key)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Engine, key);

        /// <inheritdoc />
        public string GetEngineMessage(string key, string message)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Engine, key, message);

        /// <inheritdoc />
        public string GetDesignerMessage(string key)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Designer, key);

        /// <inheritdoc />
        public string GetDesignerMessage(string key, string message)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Designer, key, message);

        /// <inheritdoc />
        public string GetWebMessage(string key)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Web, key);

        /// <inheritdoc />
        public string GetWebMessage(string key, string message)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Web, key, message);

        /// <inheritdoc />
        public string GetJobMessage(string key)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Job, key);

        /// <inheritdoc />
        public string GetJobMessage(string key, string message)
            => LocalizeUtility.GetMessage(ProjectTypeEnum.Job, key, message);

        /// <inheritdoc />
        public void SetLang(LangTypeEnum lang)
            => LanguageKeyCachedHelper.SetLang(lang);

        /// <inheritdoc />
        public LangTypeEnum GetLang()
            => LanguageKeyCachedHelper.GetLang();

        /// <inheritdoc />
        public void SetDefault()
        {
            // GetLang() 未配置时会回落 en，不能用其判断；仅在尚未显式配置时默认中文
            if (!LanguageKeyCachedHelper.IsLangConfigured())
                LanguageKeyCachedHelper.SetLang(LangTypeEnum.zh);
        }
    }
}
