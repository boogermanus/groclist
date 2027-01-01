using System.Net;
using GrocListApi.Core.Interfaces;
using GrocListApi.Core.Models;
using GrocListApi.Core.Services;
using Moq;

namespace GrocListApi.Testing.Services;

[TestFixture]
public class GroceryListItemServiceTests
{
    private const int ItemId = 1;
    private const int ListId = 10;

    private Mock<IGroceryListItemRepository> _itemRepository = null!;
    private Mock<IGroceryListRepository> _listRepository = null!;
    private GroceryListItemService _service = null!;
    
    private static GroceryListItem CreateItem(int id = ItemId) =>
        new() { Id = id, Name = "Milk", GroceryListId = ListId };

    private void SetupItem(GroceryListItem? item) =>
        _itemRepository.Setup(r => r.Get(ItemId)).ReturnsAsync(item);

    private void SetupList(GroceryList? list) =>
        _listRepository.Setup(r => r.Get(ListId)).ReturnsAsync(list);

    private static async Task AssertThrowsWithStatus(Func<Task> action, HttpStatusCode expected)
    {
        var exception = await Assert.ThrowsAsync<HttpRequestException>(action);

        Assert.That(exception!.StatusCode, Is.EqualTo(expected));
    }

    private void VerifyNeverUpdated() =>
        _itemRepository.Verify(r => r.Update(It.IsAny<GroceryListItem>()), Times.Never);

    private void VerifyNeverDeleted() =>
        _itemRepository.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);

    [SetUp]
    public void SetUp()
    {
        // Strict mocks throw on any repository call a test did not set up.
        _itemRepository = new Mock<IGroceryListItemRepository>(MockBehavior.Strict);
        _listRepository = new Mock<IGroceryListRepository>(MockBehavior.Strict);
        _service = new GroceryListItemService(_itemRepository.Object, _listRepository.Object);
    }

    [Test]
    public async Task GetAll_ReturnsItemsFromRepository()
    {
        var items = new List<GroceryListItem> { CreateItem(), CreateItem(2) };
        _itemRepository.Setup(r => r.GetAll()).ReturnsAsync(items);

        var result = await _service.GetAllAsync();

        Assert.That(result, Is.SameAs(items));
    }

    [Test]
    public async Task Get_ItemExists_ReturnsItem()
    {
        var item = CreateItem();
        _itemRepository.Setup(r => r.Get(ItemId)).ReturnsAsync(item);

        var result = await _service.GetAsync(ItemId);

        Assert.That(result, Is.SameAs(item));
    }

    [Test]
    public async Task Get_ItemDoesNotExist_ReturnsNull()
    {
        SetupItem(null);

        var result = await _service.GetAsync(ItemId);

        Assert.That(result, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Add_SavesItemAsNotCollected(bool isCollected)
    {
        var item = CreateItem();
        item.IsCollected = isCollected;
        var saved = CreateItem();
        bool? isCollectedWhenSaved = null;
        _itemRepository.Setup(r => r.Add(item))
            .Callback(() => isCollectedWhenSaved = item.IsCollected)
            .ReturnsAsync(saved);

        var result = await _service.AddAsync(item);

        Assert.That(isCollectedWhenSaved, Is.False);
        Assert.That(result, Is.SameAs(saved));
        _itemRepository.Verify(r => r.Add(item), Times.Once);
    }

    [Test]
    public async Task Update_ListIsNotComplete_ReturnsUpdatedItem()
    {
        var item = CreateItem();
        var updated = CreateItem();
        SetupItem(CreateItem());
        SetupList(new GroceryList { Id = ListId });
        _itemRepository.Setup(r => r.Update(item)).ReturnsAsync(updated);

        var result = await _service.UpdateAsync(item);

        Assert.That(result, Is.SameAs(updated));
        _itemRepository.Verify(r => r.Update(item), Times.Once);
    }

    [Test]
    public async Task Update_ChecksListOfStoredItem_NotListOfIncomingItem()
    {
        var item = CreateItem();
        item.GroceryListId = 99;
        SetupItem(CreateItem());
        SetupList(new GroceryList { Id = ListId, IsComplete = true });

        await AssertThrowsWithStatus(() => _service.UpdateAsync(item), HttpStatusCode.Conflict);

        _listRepository.Verify(r => r.Get(ListId), Times.Once);
        _listRepository.Verify(r => r.Get(99), Times.Never);
    }

    [Test]
    public async Task Update_ItemDoesNotExist_ThrowsNotFound()
    {
        SetupItem(null);

        await AssertThrowsWithStatus(() => _service.UpdateAsync(CreateItem()), HttpStatusCode.NotFound);

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Update_ListDoesNotExist_ThrowsNotFound()
    {
        SetupItem(CreateItem());
        SetupList(null);

        await AssertThrowsWithStatus(() => _service.UpdateAsync(CreateItem()), HttpStatusCode.NotFound);

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Update_ListIsComplete_ThrowsConflict()
    {
        SetupItem(CreateItem());
        SetupList(new GroceryList { Id = ListId, IsComplete = true });

        await AssertThrowsWithStatus(() => _service.UpdateAsync(CreateItem()), HttpStatusCode.Conflict);

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Delete_ListIsNotComplete_ReturnsDeletedItem()
    {
        var deleted = CreateItem();
        SetupItem(CreateItem());
        SetupList(new GroceryList { Id = ListId });
        _itemRepository.Setup(r => r.Delete(ItemId)).ReturnsAsync(deleted);

        var result = await _service.DeleteAsync(ItemId);

        Assert.That(result, Is.SameAs(deleted));
        _itemRepository.Verify(r => r.Delete(ItemId), Times.Once);
    }

    [Test]
    public async Task Delete_ItemDoesNotExist_ThrowsNotFound()
    {
        SetupItem(null);

        await AssertThrowsWithStatus(() => _service.DeleteAsync(ItemId), HttpStatusCode.NotFound);

        VerifyNeverDeleted();
    }

    [Test]
    public async Task Delete_ListDoesNotExist_ThrowsNotFound()
    {
        SetupItem(CreateItem());
        SetupList(null);

        await AssertThrowsWithStatus(() => _service.DeleteAsync(ItemId), HttpStatusCode.NotFound);

        VerifyNeverDeleted();
    }

    [Test]
    public async Task Delete_ListIsComplete_ThrowsConflict()
    {
        SetupItem(CreateItem());
        SetupList(new GroceryList { Id = ListId, IsComplete = true });

        await AssertThrowsWithStatus(() => _service.DeleteAsync(ItemId), HttpStatusCode.Conflict);

        VerifyNeverDeleted();
    }

    [Test]
    public async Task GetSuggestions_ReturnsSuggestionsFromRepository()
    {
        var suggestions = new List<string?> { "Milk", "Mint" };
        _itemRepository.Setup(r => r.GetSuggestions("Mi")).ReturnsAsync(suggestions);

        var result = await _service.GetSuggestionsAsync("Mi");

        Assert.That(result, Is.SameAs(suggestions));
    }
}
