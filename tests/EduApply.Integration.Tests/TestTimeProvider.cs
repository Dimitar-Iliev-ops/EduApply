namespace EduApply.Integration.Tests;
public sealed class TestTimeProvider : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026,12,10,0,0,0,TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}
