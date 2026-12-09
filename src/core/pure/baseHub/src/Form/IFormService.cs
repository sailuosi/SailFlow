using sailflow.hub.Resource;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.hub.Form
{
    /// <summary>
    /// 表单服务契约：表单元数据与字段-活动编辑权限（引擎不绑定宿主表单表）。
    /// </summary>
    public interface IFormService
    {
        /// <summary>列出全部表单。</summary>
        IList<Form> GetFormAll();
        /// <summary>含 conf/fields 的完整表单（设计器/运行时）。</summary>
        Form GetForm(string formId);
        /// <summary>新建或更新；返回 FormId。</summary>
        string SaveForm(Form form);
        /// <summary>按表单 Id 删除。</summary>
        bool DeleteForm(string formId);
        /// <summary>按表单与查询条件取字段-活动编辑配置。</summary>
        IList<FieldActivityEdit> GetFieldActivityEditByForm(string formId, FieldQuery query);
        /// <summary>保存字段-活动编辑信息。</summary>
        void SaveFieldActivityEditInfo(FieldActivityEditInfo info);
    }
}
