using System.Xml;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

/// <summary>sf:leaveJudge 属性优先，旧 @params JSON 只读兼容。</summary>
public class LeaveJudgeXmlTests
{
    static XmlNode LeaveNode(string innerAttrs)
    {
        var xml = $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <bpmn:userTask id=""t1"">
      <bpmn:extensionElements>
        <sf:leaveJudge {innerAttrs} />
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace("bpmn", "http://www.omg.org/spec/BPMN/20100524/MODEL");
        nsmgr.AddNamespace("sf", "http://www.sailflow.com/schema/sf");
        return doc.SelectSingleNode("//sf:leaveJudge", nsmgr)!;
    }

    [Fact]
    public void MergeParamsJson_From_Attributes()
    {
        var node = LeaveNode(@"type=""Collaborate"" completeRate=""0.6"" vetoPolicy=""Threshold""");
        var json = LeaveJudgeXml.MergeParamsJson(node);
        Assert.Contains("completeRate", json);
        Assert.Contains("0.6", json);
        Assert.Contains("Threshold", json);
        Assert.Equal("Threshold", LeaveJudgeXml.ReadVetoPolicy(node));
    }

    [Fact]
    public void MergeParamsJson_Legacy_Params_Only()
    {
        var node = LeaveNode(@"type=""Collaborate"" params=""{&quot;completeRate&quot;:1,&quot;vetoPolicy&quot;:&quot;Soft&quot;}""");
        var json = LeaveJudgeXml.MergeParamsJson(node);
        Assert.Contains("completeRate", json);
        Assert.Equal("Soft", LeaveJudgeXml.ReadVetoPolicy(node));
    }

    [Fact]
    public void MergeParamsJson_Attribute_Wins_Over_Legacy_Params()
    {
        var node = LeaveNode(
            @"type=""Collaborate"" completeRate=""0.5"" vetoPolicy=""Threshold"" params=""{&quot;completeRate&quot;:1,&quot;vetoPolicy&quot;:&quot;Any&quot;}""");
        var json = LeaveJudgeXml.MergeParamsJson(node)!;
        Assert.Contains("0.5", json);
        Assert.DoesNotContain("\"completeRate\":1", json);
        Assert.Equal("Threshold", LeaveJudgeXml.ReadVetoPolicy(node));
    }

    [Fact]
    public void ReadVetoPolicy_Falls_Back_To_Params_Json()
    {
        var node = LeaveNode(@"type=""Collaborate"" params='{""vetoPolicy"":""Soft""}'");
        Assert.Equal("Soft", LeaveJudgeXml.ReadVetoPolicy(node));
    }
}
