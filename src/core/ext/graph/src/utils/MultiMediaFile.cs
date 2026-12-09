using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 多媒体文件描述：名称、类型与内容。
    /// </summary>
    public class MultiMediaFile
    {
        /// <summary>文件名。</summary>
        public string Name { get; set; }   
        /// <summary>媒体类型。</summary>
        public MultiMediaTypeEnum MeidaType {  get; set; }
        /// <summary>内容（文本或编码数据）。</summary>
        public string Content { get; set; }
    }
}
