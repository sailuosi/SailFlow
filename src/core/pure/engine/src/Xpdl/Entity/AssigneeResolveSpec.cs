namespace sailflow.xml
{
    /// <summary>
    /// 节点办理人解析规格：主办为父 <c>sf:assigneeResolve</c>；
    /// 协办/知会为可选子节点 <c>sf:assist</c> / <c>sf:inform</c>（无子=无该席）。
    /// </summary>
    public class AssigneeResolveSpec
    {
        /// <summary>办理角色：0 主办 · 1 协办 · 2 知会。</summary>
        public int Role { get; set; }

        /// <summary>Scope 注册键（<c>type</c>）。</summary>
        public string Type { get; set; }

        /// <summary>操作模式 Fixed|Pick|Preselect（<c>selectModel</c>）。</summary>
        public string SelectModel { get; set; }

        /// <summary>Params JSON 字符串。</summary>
        public string Params { get; set; }
    }
}
