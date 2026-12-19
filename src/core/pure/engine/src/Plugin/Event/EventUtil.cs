using System;
using System.Collections.Generic;
using System.Text;

namespace sailflow.events
{
    /// <summary>
    /// 事件工具：参数拼装（Action / Script / Service / 扩展处理器共用）。
    /// </summary>
    public static class EventUtil
    {
        /// <summary>
        /// CompositeJsonValue。
        /// </summary>
        public static string CompositeJsonValue(string arguments, IEventService eventService)
        {
            var jsonValue = string.Empty;
            if (string.IsNullOrWhiteSpace(arguments))
                return jsonValue;

            var arguValue = string.Empty;
            var arguList = arguments.Split(',');

            var strBuilder = new StringBuilder(256);
            foreach (var name in arguList)
            {
                if (strBuilder.ToString() != string.Empty) strBuilder.Append(",");

                arguValue = eventService.GetVariableByScopePriority(name);
                arguValue = FormatJsonStringIfSimple(arguValue);
                strBuilder.Append(string.Format("{0}:{1}", name, arguValue));
            }

            if (strBuilder.ToString() != string.Empty)
            {
                jsonValue = string.Format("{{{0}}}", strBuilder.ToString());
            }
            return jsonValue;
        }

        /// <summary>
        /// FormatJsonStringIfSimple。
        /// </summary>
        public static string FormatJsonStringIfSimple(string jsonValue)
        {
            jsonValue = jsonValue.TrimStart().TrimEnd();
            if ((jsonValue.StartsWith('{') && jsonValue.EndsWith('}'))
                || (jsonValue.StartsWith('"') && jsonValue.EndsWith('"')))
            {
                return jsonValue;
            }
            else
            {
                return string.Format("\"{0}\"", jsonValue);
            }
        }

        /// <summary>
        /// CompositeSqlParametersValue。
        /// </summary>
        public static IDictionary<string, object> CompositeSqlParametersValue(string arguments, IEventService eventService)
        {
            var parameters = new Dictionary<string, object>();
            if (string.IsNullOrWhiteSpace(arguments))
                return parameters;

            var arguValue = string.Empty;
            var arguList = arguments.Split(',');
            foreach (var name in arguList)
            {
                arguValue = eventService.GetVariableByScopePriority(name);
                parameters[string.Format("@{0}", name)] = arguValue;
            }
            return parameters;
        }

        /// <summary>
        /// CompositeKeyValue。
        /// </summary>
        public static IDictionary<string, string> CompositeKeyValue(string arguments, IEventService eventService)
        {
            var dictionary = new Dictionary<string, string>();
            if (string.IsNullOrWhiteSpace(arguments))
                return dictionary;

            var arguValue = string.Empty;
            var arguList = arguments.Split(',');
            foreach (var name in arguList)
            {
                arguValue = eventService.GetVariableByScopePriority(name);
                dictionary.Add(name, arguValue);
            }
            return dictionary;
        }

        /// <summary>
        /// CompositeParameterValues。
        /// </summary>
        public static object[] CompositeParameterValues(string arguments, IEventService eventService)
        {
            if (string.IsNullOrWhiteSpace(arguments))
                return Array.Empty<object>();

            var arguList = arguments.Split(',');
            object[] valueArray = new object[arguList.Length];
            for (var i = 0; i < arguList.Length; i++)
            {
                valueArray[i] = eventService.GetVariableByScopePriority(arguList[i]);
            }
            return valueArray;
        }
    }
}
