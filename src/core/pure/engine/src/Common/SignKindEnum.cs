namespace sailflow.utils
{
    /// <summary>
    /// 办理对象类型（<c>sf_task.tk_sign_kind</c>）。
    /// null/0 = 人（现行默认）；每种可关联 Kind 对应一类主数据表；
    /// <see cref="Fake"/> = 无法关联主数据。口径见 theme/专题-办理任务对象属性含义界定。
    /// </summary>
    public enum SignKindEnum : int
    {
        /// <summary>用户/人（库内 null 同此）；SignId 须能在用户表解析到。</summary>
        User = 0,

        /// <summary>部门；SignId 须能在组织/部门表解析到。</summary>
        Dept = 1,

        /// <summary>角色；SignId 须能在角色表解析到。</summary>
        Role = 2,

        /// <summary>组；SignId 须能在工作组/办理组主数据解析到（≠ Leave 的 GroupId）。</summary>
        Group = 3,

        /// <summary>宿主自定义可关联池/目录；SignId 须能在宿主登记的自定义主数据中解析到。</summary>
        Custom = 4,

        // 5–8 预留：未来可关联主数据类 Kind

        /// <summary>
        /// 假主体 / 不可关联：SignId 不要求、也不得假定能在任何主数据表找到。
        /// 用于系统 JobTimer 等待令牌等引擎内置假人。
        /// </summary>
        Fake = 9
    }

    /// <summary><see cref="SignKindEnum"/> 辅助。</summary>
    public static class SignKindHelper
    {
        /// <summary>null 或 0 均视为人（可关联用户表）。</summary>
        public static bool IsPerson(int? kind) =>
            kind == null || kind == (int)SignKindEnum.User;

        /// <summary>IsPerson。</summary>
        public static bool IsPerson(short? kind) =>
            kind == null || kind == (short)SignKindEnum.User;

        /// <summary>不可关联主数据（显式 Fake）。</summary>
        public static bool IsFake(int? kind) =>
            kind == (int)SignKindEnum.Fake;

        /// <summary>IsFake。</summary>
        public static bool IsFake(short? kind) =>
            kind == (short)SignKindEnum.Fake;

        /// <summary>
        /// 是否要求 SignId 能在对应主数据表解析到。
        /// Fake=false；null/User/Dept/Role/Group/Custom=true。
        /// </summary>
        public static bool RequiresMasterLookup(int? kind) =>
            !IsFake(kind);

        /// <summary>RequiresMasterLookup。</summary>
        public static bool RequiresMasterLookup(short? kind) =>
            !IsFake(kind);
    }
}
