#nullable enable
using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using sailflow.hosting;

namespace sailflow.hosting;
/// <summary>
/// 表示 SailCollection。
/// </summary>
public sealed class SailCollection : List<SailFeatureDescriptor>, ISailCollection
{
    /// <summary>
    /// 获取或设置 Properties。
    /// </summary>
    public IDictionary<object, object?> Properties { get; } =
        new Dictionary<object, object?>();

    /// <summary>
    /// 获取或设置 ServiceCollection。
    /// </summary>
    public IServiceCollection? ServiceCollection { get; set; }

    /// <summary>
    /// AddFeature。
    /// </summary>
    public ISailCollection AddFeature(SailFeatureDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        if (string.IsNullOrWhiteSpace(descriptor.Name))
            throw new ArgumentException("SailFeatureDescriptor.Name is required.", nameof(descriptor));

        for (var i = 0; i < Count; i++)
        {
            if (string.Equals(this[i].Name, descriptor.Name, StringComparison.Ordinal)
                && this[i].Phase == descriptor.Phase)
            {
                this[i] = descriptor;
                return this;
            }
        }

        base.Add(descriptor);
        return this;
    }
}
