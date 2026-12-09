namespace sailflow.hub.Localize
{
    /// <summary>
    /// 本地化文案查询（引擎 / 设计器 / Web / 作业）。
    /// 实现位于 sailflow.localize；经 <c>UseLocalize()</c> 注册。
    /// </summary>
    public interface ILocalizeMessages
    {
        /// <summary>取引擎文案；无翻译时返回键名。</summary>
        string GetEngineMessage(string key);
        /// <summary>取引擎文案；无翻译时回退 <paramref name="message"/>。</summary>
        string GetEngineMessage(string key, string message);

        /// <summary>取设计器文案；无翻译时返回键名。</summary>
        string GetDesignerMessage(string key);
        /// <summary>取设计器文案；无翻译时回退 <paramref name="message"/>。</summary>
        string GetDesignerMessage(string key, string message);

        /// <summary>取 Web 文案；无翻译时返回键名。</summary>
        string GetWebMessage(string key);
        /// <summary>取 Web 文案；无翻译时回退 <paramref name="message"/>。</summary>
        string GetWebMessage(string key, string message);

        /// <summary>取作业文案；无翻译时返回键名。</summary>
        string GetJobMessage(string key);
        /// <summary>取作业文案；无翻译时回退 <paramref name="message"/>。</summary>
        string GetJobMessage(string key, string message);

        /// <summary>设置当前语言。</summary>
        void SetLang(LangTypeEnum lang);
        /// <summary>取当前语言。</summary>
        LangTypeEnum GetLang();
        /// <summary>恢复默认语言。</summary>
        void SetDefault();
    }
}
