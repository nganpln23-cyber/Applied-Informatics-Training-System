namespace AppliedInformaticsTraining.Tests.Unit;

public class SmokeTests
{
    [Fact]
    public void WebAssembly_IsReferenced()
    {
        var assembly = typeof(AppliedInformaticsTraining.Web.Models.ErrorViewModel).Assembly;
        Assert.Equal("AppliedInformaticsTraining.Web", assembly.GetName().Name);
    }
}
