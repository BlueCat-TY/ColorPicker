using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class SingleInstanceServiceTests
{
    [Fact]
    public void TryAcquire_WhenInstanceAlreadyRunning_SignalsExistingInstanceAndReturnsNull()
    {
        var instanceId = "ColorPicker.App.Tests." + Guid.NewGuid().ToString("N");
        using var signaled = new ManualResetEventSlim();
        using var first = SingleInstanceService.TryAcquire(() => signaled.Set(), instanceId);
        Assert.NotNull(first);

        var second = SingleInstanceService.TryAcquire(() => { }, instanceId);

        Assert.Null(second);
        Assert.True(signaled.Wait(TimeSpan.FromSeconds(5)), "已有实例应收到激活通知。");
    }

    [Fact]
    public void Dispose_AllowsNewInstanceToAcquire()
    {
        var instanceId = "ColorPicker.App.Tests." + Guid.NewGuid().ToString("N");
        var first = SingleInstanceService.TryAcquire(() => { }, instanceId);
        Assert.NotNull(first);
        first!.Dispose();

        using var second = SingleInstanceService.TryAcquire(() => { }, instanceId);

        Assert.NotNull(second);
    }
}
