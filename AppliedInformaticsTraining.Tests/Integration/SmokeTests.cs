using AppliedInformaticsTraining.Tests.Infrastructure;

namespace AppliedInformaticsTraining.Tests.Integration;

[Collection(AppCollection.Name)]
public class SmokeTests(AppFixture app)
{
    [Fact]
    public async Task Fixture_SeedsAndAdminCanLogin()
    {
        var c = await app.LoginAsync(TestData.Admin);
        var r = await c.GetAsync("/Admin/Users");
        Assert.Equal(System.Net.HttpStatusCode.OK, r.StatusCode);
    }
}
