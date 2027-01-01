using System;
using System.Collections.Generic;
using System.Linq;

namespace sailflow.biz.Approval;

/// <summary>按 BizChannel 路由；同通道重复登记失败。</summary>
public sealed class SailApprovalBusinessRegistry
{
    readonly Dictionary<string, ISailApprovalBusiness> _map;

    public SailApprovalBusinessRegistry(IEnumerable<ISailApprovalBusiness> handlers)
    {
        _map = new Dictionary<string, ISailApprovalBusiness>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in handlers)
        {
            var code = SailApprovalBusinessScope.ResolveBizChannel(h);
            if (h == null || string.IsNullOrWhiteSpace(code))
                continue;
            if (_map.ContainsKey(code))
            {
                throw new InvalidOperationException(
                    $"Duplicate approval business BizChannel '{code}'. Each BizChannel may register only once.");
            }
            _map[code] = h;
        }
    }

    public ISailApprovalBusiness? TryGet(string? bizChannel)
    {
        if (string.IsNullOrWhiteSpace(bizChannel)) return null;
        return _map.TryGetValue(bizChannel.Trim(), out var h) ? h : null;
    }

    public ISailApprovalBusiness GetRequired(string bizChannel)
    {
        var h = TryGet(bizChannel);
        if (h == null)
        {
            throw new InvalidOperationException(
                $"No approval business registered for BizChannel '{bizChannel}'.");
        }
        return h;
    }

    public IReadOnlyCollection<string> RegisteredCodes => _map.Keys.ToList();

    public IReadOnlyCollection<ISailApprovalBusiness> Handlers => _map.Values.ToList();
}
