using EduApply.Admission.BLL.Administration;
using EduApply.Admission.DAL.Configuration;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.Tests;
public sealed class StageScheduleTests
{
    private static readonly DateTimeOffset Origin=new(2027,1,1,0,0,0,TimeSpan.Zero);
    private static AdmissionStage Stage() => new()
    {
        ApplicationsOpenUtc=Origin, ApplicationsCloseUtc=Origin.AddHours(1), ReviewOpenUtc=Origin.AddHours(2),
        CorrectionDeadlineUtc=Origin.AddHours(3), ReviewCloseUtc=Origin.AddHours(4), RankingAvailableUtc=Origin.AddHours(5), PublicationNotBeforeUtc=Origin.AddHours(6)
    };
    [Theory]
    [InlineData(-1,false,false,false,false,false)]
    [InlineData(0,true,false,false,false,false)]
    [InlineData(3599,true,false,false,false,false)]
    [InlineData(3600,false,false,false,false,false)]
    [InlineData(7200,false,true,true,false,false)]
    [InlineData(10799,false,true,true,false,false)]
    [InlineData(10800,false,false,true,false,false)]
    [InlineData(14400,false,false,false,false,false)]
    [InlineData(18000,false,false,false,true,false)]
    [InlineData(21600,false,false,false,true,true)]
    public void WindowsUseInclusiveOpenAndExclusiveClose(int seconds,bool submit,bool correct,bool review,bool rank,bool publish)
    {
        var schedule=new StageSchedule(new ControlledTimeProvider(Origin.AddSeconds(seconds)));
        var window=schedule.Window(Stage());
        Assert.Equal(submit,window.CanSubmit); Assert.Equal(correct,window.CanCorrect); Assert.Equal(review,window.CanReview);
        Assert.Equal(rank,window.CanRank); Assert.Equal(publish,window.PublicationTimeReached);
        var inactive=schedule.Window(Stage(),false);
        Assert.Equal("Inactive",inactive.State); Assert.False(inactive.CanSubmit || inactive.CanCorrect || inactive.CanReview || inactive.CanRank || inactive.PublicationTimeReached);
    }
    [Fact]
    public void InvalidTimelineAndNonUtcOffsetsAreRejected()
    {
        var stage=Stage(); stage.CorrectionDeadlineUtc=stage.ReviewOpenUtc;
        Assert.Throws<ApiFailureException>(()=>StageSchedule.Validate(stage));
        stage=Stage(); stage.ApplicationsOpenUtc=stage.ApplicationsOpenUtc.ToOffset(TimeSpan.FromHours(2));
        Assert.Throws<ApiFailureException>(()=>StageSchedule.Validate(stage));
    }
    [Fact]
    public void OffsetZeroUtcDoesNotDependOnSofiaDaylightSaving()
    {
        var zone=TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");
        var spring=new DateTimeOffset(2027,3,28,1,0,0,TimeSpan.Zero);
        Assert.Equal(4,TimeZoneInfo.ConvertTime(spring,zone).Hour);
        Assert.Equal(2,TimeZoneInfo.ConvertTime(spring.AddHours(-1),zone).Hour);
        var stage=Stage(); var clock=new ControlledTimeProvider(stage.ApplicationsCloseUtc.AddTicks(-1)); var schedule=new StageSchedule(clock);
        Assert.True(schedule.Window(stage).CanSubmit); clock.Now=stage.ApplicationsCloseUtc;
        Assert.False(schedule.Window(stage).CanSubmit);
    }
}
