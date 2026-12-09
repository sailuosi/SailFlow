using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.data
{
    /// <summary>
    /// SQL 比较运算符。
    /// </summary>
    public enum Operator
    {
        /// <summary>等于。</summary>
        Eq = 1,

        /// <summary>大于等于。</summary>
        Ge = 2,

        /// <summary>大于。</summary>
        Gt = 3,

        /// <summary>小于等于。</summary>
        Le = 4,

        /// <summary>小于。</summary>
        Lt = 5,

        /// <summary>不等于。</summary>
        Nq = 6,

        /// <summary>模糊匹配。</summary>
        Like = 7
    }

    /// <summary>
    /// 在初始 SQL 上追加条件与排序的文本构造器。
    /// </summary>
    public class StringSQLBuilder
    {
        private StringBuilder stringSQLBuilder = new StringBuilder(1024);

        public StringSQLBuilder(string sql)
        {
            stringSQLBuilder.Append(sql);
        }

        private string GetStringOperator(Operator op)
        {
            var strOperator = string.Empty;
            if (op == Operator.Eq)
            {
                strOperator = "=";
            }
            else if (op == Operator.Le)
            {
                strOperator = "<=";
            }
            else if(op == Operator.Lt)
            {
                strOperator = "<";
            }
            else if(op == Operator.Ge)
            {
                strOperator = ">=";
            }
            else if(op == Operator.Gt)
            {
                strOperator = ">";
            }
            else if (op == Operator.Nq)
            {
                strOperator = "<>";
            }
            else if (op == Operator.Like)
            {
                strOperator = "like";
            }
            return strOperator;
        }

        /// <summary>
        /// 追加 AND 条件。
        /// </summary>
        /// <param name="field">字段名。</param>
        /// <param name="op">比较运算符。</param>
        /// <param name="variable">比较值（调用方负责字面量格式）。</param>
        public void And(string field, Operator op, dynamic variable)
        {
            var strOperator = GetStringOperator(op);
            var condition = string.Empty;
            if (op != Operator.Like)
            {
                condition = string.Format(" AND {0}{1}{2}", field, strOperator, variable);
            }
            else
            {
                condition = string.Format(" AND {0} {1} {2}", field, strOperator, variable);
            }
            
            stringSQLBuilder.Append(condition);
        }

        /// <summary>
        /// 追加 ORDER BY 子句。
        /// </summary>
        /// <param name="field">排序字段。</param>
        /// <param name="isDesc">为 true 时降序。</param>
        public void OrderBy(string field, bool isDesc = false)
        {
            var strOrderBy = string.Empty;
            if (isDesc == false)
            {
                strOrderBy = string.Format(" ORDER BY {0} ", field);
            }
            else
            {
                strOrderBy = string.Format(" ORDER BY {0} DESC", field);
            }
            stringSQLBuilder.Append(strOrderBy);
        }

        /// <summary>
        /// 返回已拼接的 SQL 文本。
        /// </summary>
        /// <returns>当前 SQL 文本。</returns>
        public string GetSQL()
        {
            return stringSQLBuilder.ToString();
        }
             
    }
}
