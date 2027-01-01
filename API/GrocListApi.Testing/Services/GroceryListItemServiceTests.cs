using System.Net;
using GrocListApi.Core.Interfaces;
using GrocListApi.Core.Models;
using GrocListApi.Core.Services;
using Moq;

namespace GrocListApi.Testing.Services;

[TestFixture]
public class GroceryListItemServiceTests : GroceryServiceTestsBase
{
    private const int ItemId = 1;
    private const int OtherListId = 99;
    private const string OwnerId = "owner-id";
    private const string SharedUserId = "shared-user-id";
    private const string StrangerId = "stranger-id";

    private Mock<IGroceryListItemRepository> _itemRepository = null!;
    private Mock<IGroceryListUserRepository> _listUserRepository = null!;
    private Mock<IUserService> _userService = null!;
    private GroceryListItemService _service = null!;

    private static GroceryList CreateList(bool isComplete = false) =>
        new() { Id = ListId, UserId = OwnerId, IsComplete = isComplete };

    private static GroceryListItem CreateItem(int id = ItemId) =>
        new() { Id = id, Name = "Milk", GroceryListId = ListId };

    private void SetupItem(GroceryListItem? item) =>
        _itemRepository.Setup(r => r.Get(ItemId)).ReturnsAsync(item);

    private void SetupCurrentUser(string userId) =>
        _userService.Setup(s => s.CurrentUserId).Returns(userId);

    private void SetupStranger()
    {
        SetupCurrentUser(StrangerId);
        _listUserRepository.Setup(r => r.GetForGroceryListAndUser(ListId, StrangerId))
            .ReturnsAsync((GroceryListUser?)null);
    }

    private void SetupSharedUser()
    {
        SetupCurrentUser(SharedUserId);
        _listUserRepository.Setup(r => r.GetForGroceryListAndUser(ListId, SharedUserId))
            .ReturnsAsync(new GroceryListUser { GroceryListId = ListId, UserId = SharedUserId });
    }

    private void VerifyNeverAdded() =>
        _itemRepository.Verify(r => r.Add(It.IsAny<GroceryListItem>()), Times.Never);

    private void VerifyNeverUpdated() =>
        _itemRepository.Verify(r => r.Update(It.IsAny<GroceryListItem>()), Times.Never);

    private void VerifyNeverDeleted() =>
        _itemRepository.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);

    [SetUp]
    public void SetUp()
    {
        _itemRepository = new Mock<IGroceryListItemRepository>(MockBehavior.Strict);
        _listUserRepository = new Mock<IGroceryListUserRepository>(MockBehavior.Strict);
        _userService = new Mock<IUserService>(MockBehavior.Strict);
        SetupCurrentUser(OwnerId);
        _service = new GroceryListItemService(_itemRepository.Object, ListRepository.Object,
            _listUserRepository.Object, _userService.Object);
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
        SetupItem(item);
        SetupList(CreateList());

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
        SetupList(CreateList());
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
        SetupList(CreateList());
        _itemRepository.Setup(r => r.Update(item)).ReturnsAsync(updated);

        var result = await _service.UpdateAsync(item);

        Assert.That(result, Is.SameAs(updated));
        _itemRepository.Verify(r => r.Update(item), Times.Once);
    }

    [Test]
    public async Task Update_ChecksListOfStoredItem_NotListOfIncomingItem()
    {
        var item = CreateItem();
        item.GroceryListId = OtherListId;
        SetupItem(CreateItem());
        SetupList(CreateList(isComplete: true));

        await AssertThrowsWithStatus(() => _service.UpdateAsync(item), HttpStatusCode.Conflict);

        ListRepository.Verify(r => r.Get(ListId), Times.Once);
        ListRepository.Verify(r => r.Get(OtherListId), Times.Never);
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
        SetupList(CreateList(isComplete: true));

        await AssertThrowsWithStatus(() => _service.UpdateAsync(CreateItem()), HttpStatusCode.Conflict);

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Delete_ListIsNotComplete_ReturnsDeletedItem()
    {
        var deleted = CreateItem();
        SetupItem(CreateItem());
        SetupList(CreateList());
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
        SetupList(CreateList(isComplete: true));

        await AssertThrowsWithStatus(() => _service.DeleteAsync(ItemId), HttpStatusCode.Conflict);

        VerifyNeverDeleted();
    }

    [Test]
    public void Get_UserHasNoAccess_ThrowsUnauthorized()
    {
        SetupItem(CreateItem());
        SetupList(CreateList());
        SetupStranger();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.GetAsync(ItemId));
    }

    [Test]
    public void Add_UserHasNoAccess_ThrowsUnauthorized()
    {
        SetupList(CreateList());
        SetupStranger();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.AddAsync(CreateItem()));

        VerifyNeverAdded();
    }

    [Test]
    public async Task Add_ListDoesNotExist_ThrowsNotFound()
    {
        SetupList(null);

        await AssertThrowsWithStatus(() => _service.AddAsync(CreateItem()), HttpStatusCode.NotFound);

        VerifyNeverAdded();
    }

    [Test]
    public void Update_UserHasNoAccess_ThrowsUnauthorized()
    {
        SetupItem(CreateItem());
        SetupList(CreateList());
        SetupStranger();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.UpdateAsync(CreateItem()));

        VerifyNeverUpdated();
    }

    [Test]
    public void Update_MovesItemToInaccessibleList_ThrowsUnauthorized()
    {
        var item = CreateItem();
        item.GroceryListId = OtherListId;
        SetupItem(CreateItem());
        SetupList(CreateList());
        ListRepository.Setup(r => r.Get(OtherListId))
            .ReturnsAsync(new GroceryList { Id = OtherListId, UserId = StrangerId });
        _listUserRepository.Setup(r => r.GetForGroceryListAndUser(OtherListId, OwnerId))
            .ReturnsAsync((GroceryListUser?)null);

        Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.UpdateAsync(item));

        VerifyNeverUpdated();
    }

    [Test]
    public void Delete_UserHasNoAccess_ThrowsUnauthorized()
    {
        SetupItem(CreateItem());
        SetupList(CreateList());
        SetupStranger();

        Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.DeleteAsync(ItemId));

        VerifyNeverDeleted();
    }

    [Test]
    public async Task SharedUser_CanGetAddUpdateAndDelete()
    {
        var item = CreateItem();
        SetupItem(item);
        SetupList(CreateList());
        SetupSharedUser();
        _itemRepository.Setup(r => r.Add(item)).ReturnsAsync(item);
        _itemRepository.Setup(r => r.Update(item)).ReturnsAsync(item);
        _itemRepository.Setup(r => r.Delete(ItemId)).ReturnsAsync(item);

        Assert.That(await _service.GetAsync(ItemId), Is.SameAs(item));
        Assert.That(await _service.AddAsync(item), Is.SameAs(item));
        Assert.That(await _service.UpdateAsync(item), Is.SameAs(item));
        Assert.That(await _service.DeleteAsync(ItemId), Is.SameAs(item));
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
