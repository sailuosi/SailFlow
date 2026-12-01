using System.Xml;
using sailflow.xml;
using Xunit;

namespace sailflow.engine.tests;

public class OpinionWallVotePublishTests
{
    [Fact]
    public void Vote_With_Custom_Attitude_Is_Rejected()
    {
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <sf:opinionWall enable=""true"">
      <sf:opinionGroup key=""g1"" title=""一组"" sort=""1"" />
    </sf:opinionWall>
    <bpmn:userTask id=""t1"">
      <bpmn:extensionElements>
        <sf:opinionPolicy groupKey=""g1"" attitudeModel=""Vote"">
          <sf:attitude code=""Yes"" label=""同意"" bindVerb=""Approve"" />
        </sf:opinionPolicy>
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var errors = OpinionWallXml.ValidateForPublish(doc);
        Assert.Contains(errors, e => e.Contains("Vote", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Threshold_Without_Refuse_Path_Is_Rejected()
    {
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <bpmn:userTask id=""t2"">
      <bpmn:extensionElements>
        <sf:leaveJudge type=""Collaborate"" params='{""completeRate"":0.6,""vetoPolicy"":""Threshold""}' />
        <sf:opinionPolicy groupKey=""g1"" showAttitude=""true"">
          <sf:attitude code=""agree"" label=""同意"" />
        </sf:opinionPolicy>
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var errors = OpinionWallXml.ValidateForPublish(doc);
        Assert.Contains(errors, e => e.Contains("vetoPolicy", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Vote_Without_Custom_Attitude_Is_Ok()
    {
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <sf:opinionWall enable=""true"">
      <sf:opinionGroup key=""g1"" title=""一组"" sort=""1"" />
    </sf:opinionWall>
    <bpmn:userTask id=""t3"">
      <bpmn:extensionElements>
        <sf:leaveJudge type=""Collaborate"" params='{""completeRate"":0.6,""vetoPolicy"":""Threshold""}' />
        <sf:opinionPolicy groupKey=""g1"" attitudeModel=""Vote"" />
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var errors = OpinionWallXml.ValidateForPublish(doc);
        Assert.DoesNotContain(errors, e => e.Contains("禁止", StringComparison.Ordinal));
        Assert.DoesNotContain(errors, e => e.Contains("反对计票", StringComparison.Ordinal));
        Assert.DoesNotContain(errors, e => e.Contains("主提交键", StringComparison.Ordinal));
    }

    [Fact]
    public void Vote_With_Both_Submit_Disabled_Is_Rejected()
    {
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <bpmn:userTask id=""t4"">
      <bpmn:extensionElements>
        <sf:opinionPolicy attitudeModel=""Vote"" />
        <sf:ButtonsSetting>
          <sf:button id=""Approve"" enable=""false"" />
          <sf:button id=""VoteSubmit"" enable=""false"" />
        </sf:ButtonsSetting>
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var errors = OpinionWallXml.ValidateForPublish(doc);
        Assert.Contains(errors, e => e.Contains("主提交键", StringComparison.Ordinal));
    }

    [Fact]
    public void Vote_With_VoteSubmit_Enabled_Is_Ok()
    {
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <bpmn:userTask id=""t5"">
      <bpmn:extensionElements>
        <sf:opinionPolicy attitudeModel=""Vote"" />
        <sf:ButtonsSetting>
          <sf:button id=""Approve"" enable=""false"" />
          <sf:button id=""VoteSubmit"" enable=""true"" attitudeRequire=""true"" />
        </sf:ButtonsSetting>
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var errors = OpinionWallXml.ValidateForPublish(doc);
        Assert.DoesNotContain(errors, e => e.Contains("主提交键", StringComparison.Ordinal));
    }

    [Fact]
    public void Threshold_Disagree_Bind_Reject_Is_Rejected()
    {
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<bpmn:definitions xmlns:bpmn=""http://www.omg.org/spec/BPMN/20100524/MODEL""
                  xmlns:sf=""http://www.sailflow.com/schema/sf"">
  <bpmn:process id=""p1"">
    <bpmn:userTask id=""t6"">
      <bpmn:extensionElements>
        <sf:leaveJudge type=""Collaborate"" params='{""completeRate"":0.6,""vetoPolicy"":""Threshold""}' />
        <sf:opinionPolicy showAttitude=""true"">
          <sf:attitude code=""Disagree"" label=""不同意"" bindVerb=""Reject"" seatEffect=""Refused"" />
        </sf:opinionPolicy>
      </bpmn:extensionElements>
    </bpmn:userTask>
  </bpmn:process>
</bpmn:definitions>";
        var doc = new XmlDocument();
        doc.LoadXml(xml);
        var errors = OpinionWallXml.ValidateForPublish(doc);
        Assert.Contains(errors, e => e.Contains("bindVerb=Reject", StringComparison.OrdinalIgnoreCase));
    }
}
