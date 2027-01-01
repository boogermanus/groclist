using System.Net;
using GrocListApi.Core.Interfaces;
using GrocListApi.Core.Models;
using Moq;

namespace GrocListApi.Testing.Services;

public abstract class GroceryServiceTestsBase
{
    protected const int ListId = 10;

    protected Mock<IGroceryListRepository> ListRepository { get; private set; } = null!;

    // NUnit runs base class SetUp methods before those of the derived fixture.
    [SetUp]
    public void SetUpListRepository()
    {
        // Strict mocks throw on any repository call a test did not set up.
        ListRepository = new Mock<IGroceryListRepository>(MockBehavior.Strict);
    }

    protected void SetupList(GroceryList? list) =>
        ListRepository.Setup(r => r.Get(ListId)).ReturnsAsync(list);

    protected static async Task AssertThrowsWithStatus(Func<Task> action, HttpStatusCode expected)
    {
        var exception = await Assert.ThrowsAsync<HttpRequestException>(action);

        Assert.That(exception!.StatusCode, Is.EqualTo(expected));
    }
}
