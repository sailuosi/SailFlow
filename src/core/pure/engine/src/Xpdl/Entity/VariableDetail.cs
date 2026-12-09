using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// 活动/流程上的变量定义明细（设计器侧）：名、类型、方向、默认值与引用。
    /// </summary>
    public class VariableDetail
    {
        /// <summary>变量名。</summary>
        public string Name { get; set; }
        /// <summary>数据类型。</summary>
        public VariableDataTypeEnum DataType { get; set; }
        /// <summary>默认值。</summary>
        public string DefaultValue { get; set; }
        /// <summary>输入/输出方向。</summary>
        public VariableDirectionTypeEnum DirectionType { get; set; }
        /// <summary>是否被其它节点引用。</summary>
        public Boolean IsReferenced { get; set; }
        /// <summary>是否必填。</summary>
        public Boolean IsRequired { get; set; }
        /// <summary>变量引用明细（源节点/变量名）。</summary>
        public VariableRefDetail VariableRefDetail { get; set; }
    }

    /// <summary>变量方向：输入或输出。</summary>
    public enum VariableDirectionTypeEnum
    {
        /// <summary>输入。</summary>
        Input = 1,

        /// <summary>输出。</summary>
        Output = 2
    }

    /// <summary>变量数据类型。</summary>
    public enum VariableDataTypeEnum
    {
        /// <summary>字符串。</summary>
        String = 1,

        /// <summary>整数。</summary>
        Integer = 2,

        /// <summary>双精度。</summary>
        Double = 3,

        /// <summary>布尔。</summary>
        Boolean = 4,

        /// <summary>日期时间。</summary>
        DateTime = 5,

        /// <summary>对象。</summary>
        Object = 6
    }

    /// <summary>变量引用：指向源节点与变量名。</summary>
    public class VariableRefDetail
    {
        /// <summary>源引用（节点等）。</summary>
        public string SourceRef { get; set; }
        /// <summary>被引用变量名。</summary>
        public string VariableName { get; set; }
    }
}