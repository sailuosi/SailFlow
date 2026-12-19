using System;
using System.Reflection;
using System.Linq;
using System.Linq.Expressions;
using sailflow.hub.Localize;

namespace sailflow.utils
{
    /// <summary>
    /// Reflection Helper
    /// </summary>
    public static class ReflectionHelper
    {
        /// <summary>
        /// 在已加载程序集中按类型全名或短名解析并创建实例（LocalService 等）。
        /// 宿主须通过项目引用等方式加载实现程序集，不再从 Plugins 目录 LoadFrom。
        /// </summary>
        public static T GetSpecialInstance<T>(string fullName) where T : class
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ApplicationException(LocalizeMessagesLocator.Current.GetEngineMessage(
                    "reflectionhelper.GetSpecialInstance.error", fullName ?? string.Empty));

            var trimmed = fullName.Trim();
            var type = ResolveType<T>(trimmed);
            if (type == null)
                throw new ApplicationException(LocalizeMessagesLocator.Current.GetEngineMessage(
                    "reflectionhelper.GetSpecialInstance.error", trimmed));

            return Activator.CreateInstance(type, true) as T
                ?? throw new ApplicationException(LocalizeMessagesLocator.Current.GetEngineMessage(
                    "reflectionhelper.GetSpecialInstance.error", trimmed));
        }

        static Type ResolveType<T>(string trimmed) where T : class
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(t => t != null).ToArray()!;
                }
                catch
                {
                    continue;
                }

                var match = types.FirstOrDefault(x =>
                    x != null
                    && typeof(T).IsAssignableFrom(x)
                    && !x.IsInterface
                    && !x.IsAbstract
                    && x.FullName != null
                    && x.FullName.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    return match;

                match = types.FirstOrDefault(x =>
                    x != null
                    && typeof(T).IsAssignableFrom(x)
                    && !x.IsInterface
                    && !x.IsAbstract
                    && x.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    return match;
            }

            return Type.GetType(trimmed, throwOnError: false, ignoreCase: true);
        }

        /// <summary>
        /// Get Property
        /// </summary>
        public static MemberInfo GetProperty(LambdaExpression lambda)
        {
            Expression expression = lambda;
            for (; ; )
            {
                switch (expression.NodeType)
                {
                    case ExpressionType.Lambda:
                        expression = ((LambdaExpression)expression).Body;
                        break;
                    case ExpressionType.Convert:
                        expression = ((UnaryExpression)expression).Operand;
                        break;
                    case ExpressionType.MemberAccess:
                        MemberExpression memberExpression = (MemberExpression)expression;
                        MemberInfo mi = memberExpression.Member;
                        return mi;
                    default:
                        return null;
                }
            }
        }
    }
}
