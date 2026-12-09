using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.utils
{
    /// <summary>
    /// 多媒体/附件类型枚举。
    /// </summary>
    public enum MultiMediaTypeEnum
    {
        /// <summary>未知。</summary>
        Unknown = 0,

        /// <summary>纯文本。</summary>
        Text = 1,

        /// <summary>图片。</summary>
        Image = 2,

        /// <summary>音频。</summary>
        Audio = 3,

        /// <summary>视频。</summary>
        Video = 4,

        /// <summary>文档。</summary>
        Document = 5,

        /// <summary>电子表格。</summary>
        Spreadsheet = 6,

        /// <summary>演示文稿。</summary>
        Presentation = 7,

        /// <summary>压缩包。</summary>
        Zip = 8,

        /// <summary>代码文件。</summary>
        Code = 9,

        /// <summary>SQL 脚本。</summary>
        Sql = 10,

        /// <summary>字体。</summary>
        Font = 11,

        /// <summary>三维模型。</summary>
        Model3D = 12,

        /// <summary>CAD 文件。</summary>
        CAD = 13,

        /// <summary>矢量图（如 SVG）。</summary>
        VectorImage = 14,

        /// <summary>电子书。</summary>
        EBook = 15,

        /// <summary>配置文件。</summary>
        Configuration = 16,

        /// <summary>网页（HTML 等）。</summary>
        Web = 18,

        /// <summary>数据文件。</summary>
        Data = 19,

        /// <summary>字体文件（别名项）。</summary>
        FontFile = 20,

        /// <summary>系统文件。</summary>
        System = 21,

        /// <summary>VR 资源。</summary>
        VR = 22,

        /// <summary>AR 资源。</summary>
        AR = 23,

        /// <summary>AI 模型文件。</summary>
        AIModel = 24
    }
}
