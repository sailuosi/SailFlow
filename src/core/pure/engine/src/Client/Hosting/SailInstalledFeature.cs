using System;
using System.Collections.Generic;
using sailflow.hosting;

namespace sailflow.hosting;
/// <summary>Build 完成后挂在 <see cref="SailClient"/> 上的已装能力快照。</summary>
public sealed class SailInstalledFeature
{
    /// <summary>
    /// 获取或设置 Name。
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// 获取或设置 Phase。
    /// </summary>
    public SailFeaturePhase Phase { get; init; }

    /// <summary>
    /// 获取或设置 Order。
    /// </summary>
    public int Order { get; init; }

    /// <summary>
    /// 获取或设置 DependsOn。
    /// </summary>
    public IReadOnlyList<string> DependsOn { get; init; } = Array.Empty<string>();
}
