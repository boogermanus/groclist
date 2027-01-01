using System.Net;
using GrocListApi.Core.ApiModels;
using GrocListApi.Core.Interfaces;
using GrocListApi.Core.Models;
using GrocListApi.Core.Services;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace GrocListApi.Testing.Services;

[TestFixture]
public class GroceryListServiceTests : GroceryServiceTestsBase
{
    private const int ListUserId = 5;
    private const string OwnerId = "owner-id";
    private const string SharedUserId = "shared-user-id";
    private const string SharedUsername = "shared-user";
    private const string StrangerId = "stranger-id";

    private Mock<IUserService> _userService = null!;
    private Mock<IGroceryListUserRepository> _listUserRepository = null!;
    private Mock<UserManager<User>> _userManager = null!;
    private GroceryListService _service = null!;

    private static GroceryList CreateList(int id = ListId, bool isComplete = false) =>
        new() { Id = id, Name = "Weekly shop", UserId = OwnerId, IsComplete = isComplete };

    private static GroceryListUser CreateListUser() =>
        new()
        {
            Id = ListUserId,
            GroceryListId = ListId,
            UserId = SharedUserId,
            User = new User { Id = SharedUserId, UserName = SharedUsername }
        };

    private static GroceryListUserModel CreateListUserModel(string userId = "") =>
        new() { GroceryListId = ListId, Username = SharedUsername, UserId = userId };

    private void SetupCurrentUser(string userId) =>
        _userService.Setup(s => s.CurrentUserId).Returns(userId);

    private void SetupListUsers(params GroceryListUser[] users) =>
        _listUserRepository.Setup(r => r.GetGroceryListUsersForGroceryList(ListId)).ReturnsAsync(users);

    private void SetupListUser(GroceryListUser? listUser) =>
        _listUserRepository.Setup(r => r.GetForGroceryListAndUser(ListId, SharedUserId)).ReturnsAsync(listUser);

    private void SetupUserLookup(User? user) =>
        _userManager.Setup(m => m.FindByNameAsync(SharedUsername)).ReturnsAsync(user);

    private void VerifyNeverUpdated() =>
        ListRepository.Verify(r => r.Update(It.IsAny<GroceryList>()), Times.Never);

    private void VerifyNeverDeleted() =>
        ListRepository.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);

    private void VerifyListUserNeverAdded() =>
        _listUserRepository.Verify(r => r.Add(It.IsAny<GroceryListUser>()), Times.Never);

    private void VerifyListUserNeverDeleted() =>
        _listUserRepository.Verify(r => r.Delete(It.IsAny<int>()), Times.Never);

    private static void AssertMatchesListUser(GroceryListUserModel? result)
    {
        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Id, Is.EqualTo(ListUserId));
        Assert.That(result.GroceryListId, Is.EqualTo(ListId));
        Assert.That(result.UserId, Is.EqualTo(SharedUserId));
        Assert.That(result.Username, Is.EqualTo(SharedUsername));
    }

    [SetUp]
    public void SetUp()
    {
        _userService = new Mock<IUserService>(MockBehavior.Strict);
        _listUserRepository = new Mock<IGroceryListUserRepository>(MockBehavior.Strict);
        // Not strict: the UserManager constructor sets virtual properties, which a strict mock rejects.
        _userManager = new Mock<UserManager<User>>(
            Mock.Of<IUserStore<User>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        _service = new GroceryListService(ListRepository.Object, _userService.Object,
            _listUserRepository.Object, _userManager.Object);

        SetupCurrentUser(OwnerId);
    }

    [Test]
    public async Task GetAll_NoCurrentUser_ReturnsAllLists()
    {
        var lists = new List<GroceryList> { CreateList(), CreateList(11) };
        SetupCurrentUser(string.Empty);
        ListRepository.Setup(r => r.GetAll()).ReturnsAsync(lists);

        var result = await _service.GetAllAsync();

        Assert.That(result, Is.SameAs(lists));
    }

    [Test]
    public async Task GetAll_CurrentUser_ReturnsListsForUser()
    {
        var lists = new List<GroceryList> { CreateList() };
        ListRepository.Setup(r => r.GetGroceryListsForUser(OwnerId)).ReturnsAsync(lists);

        var result = await _service.GetAllAsync();

        Assert.That(result, Is.SameAs(lists));
    }

    [Test]
    public async Task GetById_ListExists_ReturnsList()
    {
        var list = CreateList();
        SetupList(list);

        var result = await _service.GetByIdAsync(ListId);

        Assert.That(result, Is.SameAs(list));
    }

    [Test]
    public async Task GetById_ListDoesNotExist_ReturnsNull()
    {
        SetupList(null);

        var result = await _service.GetByIdAsync(ListId);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task Get_ListExistsForCurrentUser_ReturnsList()
    {
        var list = CreateList();
        ListRepository.Setup(r => r.Get(ListId, OwnerId)).ReturnsAsync(list);

        var result = await _service.GetAsync(ListId);

        Assert.That(result, Is.SameAs(list));
    }

    [Test]
    public async Task Get_ListDoesNotExistForCurrentUser_ReturnsNull()
    {
        ListRepository.Setup(r => r.Get(ListId, OwnerId)).ReturnsAsync((GroceryList?)null);

        var result = await _service.GetAsync(ListId);

        Assert.That(result, Is.Null);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Add_SavesListAsNotCompleteWithUtcCreatedDate(bool isComplete)
    {
        var list = CreateList(isComplete: isComplete);
        var saved = CreateList();
        bool? isCompleteWhenSaved = null;
        DateTime? createdDateWhenSaved = null;
        ListRepository.Setup(r => r.Add(list))
            .Callback(() =>
            {
                isCompleteWhenSaved = list.IsComplete;
                createdDateWhenSaved = list.CreatedDate;
            })
            .ReturnsAsync(saved);

        var before = DateTime.UtcNow;
        var result = await _service.AddAsync(list);
        var after = DateTime.UtcNow;

        Assert.That(isCompleteWhenSaved, Is.False);
        Assert.That(createdDateWhenSaved, Is.InRange(before, after));
        Assert.That(createdDateWhenSaved!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
        Assert.That(result, Is.SameAs(saved));
        ListRepository.Verify(r => r.Add(list), Times.Once);
    }

    [TestCase(OwnerId)]
    [TestCase(SharedUserId)]
    public async Task Update_UserHasAccess_ReturnsUpdatedList(string currentUserId)
    {
        var list = CreateList();
        var updated = CreateList();
        SetupCurrentUser(currentUserId);
        SetupList(CreateList());
        SetupListUsers(CreateListUser());
        ListRepository.Setup(r => r.Update(list)).ReturnsAsync(updated);

        var result = await _service.UpdateAsync(list);

        Assert.That(result, Is.SameAs(updated));
        ListRepository.Verify(r => r.Update(list), Times.Once);
    }

    [Test]
    public async Task Update_ListDoesNotExist_ThrowsNotFound()
    {
        SetupList(null);

        await AssertThrowsWithStatus(() => _service.UpdateAsync(CreateList()), HttpStatusCode.NotFound);

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Update_ChecksOwnerOfStoredList_NotOwnerOfIncomingList()
    {
        var list = CreateList();
        list.UserId = StrangerId;
        SetupCurrentUser(StrangerId);
        SetupList(CreateList());
        SetupListUsers(CreateListUser());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.UpdateAsync(list));

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Update_StoredListIsComplete_ThrowsConflict()
    {
        SetupList(CreateList(isComplete: true));
        SetupListUsers();

        await AssertThrowsWithStatus(() => _service.UpdateAsync(CreateList()), HttpStatusCode.Conflict);

        VerifyNeverUpdated();
    }

    [Test]
    public async Task Delete_UserIsOwner_ReturnsDeletedList()
    {
        var deleted = CreateList();
        SetupList(CreateList());
        ListRepository.Setup(r => r.Delete(ListId)).ReturnsAsync(deleted);

        var result = await _service.DeleteAsync(ListId);

        Assert.That(result, Is.SameAs(deleted));
        ListRepository.Verify(r => r.Delete(ListId), Times.Once);
    }

    [Test]
    public async Task Delete_ListDoesNotExist_ThrowsNotFound()
    {
        SetupList(null);

        await AssertThrowsWithStatus(() => _service.DeleteAsync(ListId), HttpStatusCode.NotFound);

        VerifyNeverDeleted();
    }

    [Test]
    public async Task Delete_UserIsNotOwner_ThrowsUnauthorized()
    {
        SetupCurrentUser(SharedUserId);
        SetupList(CreateList());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _service.DeleteAsync(ListId));

        VerifyNeverDeleted();
    }

    [Test]
    public async Task Delete_ListIsComplete_ThrowsConflict()
    {
        SetupList(CreateList(isComplete: true));

        await AssertThrowsWithStatus(() => _service.DeleteAsync(ListId), HttpStatusCode.Conflict);

        VerifyNeverDeleted();
    }

    [Test]
    public async Task GetAllForUser_ReturnsListsForCurrentUser()
    {
        var lists = new List<GroceryList> { CreateList(), CreateList(11) };
        ListRepository.Setup(r => r.GetAllGroceryListForUser(OwnerId)).ReturnsAsync(lists);

        var result = await _service.GetAllForUserAsync();

        Assert.That(result, Is.SameAs(lists));
    }

    [Test]
    public async Task GetSuggestions_ReturnsSuggestionsFromRepository()
    {
        var suggestions = new List<string?> { "Weekly shop", "Weekend" };
        ListRepository.Setup(r => r.GetSuggestions("We")).ReturnsAsync(suggestions);

        var result = await _service.GetSuggestionsAsync("We");

        Assert.That(result, Is.SameAs(suggestions));
    }

    [Test]
    public async Task AddUserToGroceryList_UserNotOnList_AddsUserFoundByUsername()
    {
        GroceryListUser? added = null;
        SetupList(CreateList());
        SetupUserLookup(new User { Id = SharedUserId, UserName = SharedUsername });
        SetupListUser(null);
        _listUserRepository.Setup(r => r.Add(It.IsAny<GroceryListUser>()))
            .Callback<GroceryListUser>(u => added = u)
            .ReturnsAsync(CreateListUser());

        // The incoming user id must be ignored in favour of the looked up user's id.
        var result = await _service.AddUserToGroceryListAsync(CreateListUserModel(StrangerId));

        Assert.That(added, Is.Not.Null);
        Assert.That(added!.GroceryListId, Is.EqualTo(ListId));
        Assert.That(added.UserId, Is.EqualTo(SharedUserId));
        AssertMatchesListUser(result);
        _listUserRepository.Verify(r => r.Add(It.IsAny<GroceryListUser>()), Times.Once);
    }

    [Test]
    public async Task AddUserToGroceryList_UserAlreadyOnList_ReturnsExisting()
    {
        SetupList(CreateList());
        SetupUserLookup(new User { Id = SharedUserId, UserName = SharedUsername });
        SetupListUser(CreateListUser());

        var result = await _service.AddUserToGroceryListAsync(CreateListUserModel());

        AssertMatchesListUser(result);
        VerifyListUserNeverAdded();
    }

    [Test]
    public async Task AddUserToGroceryList_UserDoesNotExist_ThrowsNotFound()
    {
        SetupList(CreateList());
        SetupUserLookup(null);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => _service.AddUserToGroceryListAsync(CreateListUserModel()));

        Assert.That(exception!.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(exception.Message, Does.Contain(SharedUsername));
        VerifyListUserNeverAdded();
    }

    [Test]
    public async Task AddUserToGroceryList_UsernameIsEmpty_ThrowsNotFoundWithoutLookup()
    {
        var model = CreateListUserModel();
        model.Username = string.Empty;
        SetupList(CreateList());

        await AssertThrowsWithStatus(() => _service.AddUserToGroceryListAsync(model), HttpStatusCode.NotFound);

        _userManager.Verify(m => m.FindByNameAsync(It.IsAny<string>()), Times.Never);
        VerifyListUserNeverAdded();
    }

    [Test]
    public async Task AddUserToGroceryList_CurrentUserIsNotOwner_ThrowsUnauthorized()
    {
        SetupCurrentUser(SharedUserId);
        SetupList(CreateList());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.AddUserToGroceryListAsync(CreateListUserModel()));

        VerifyListUserNeverAdded();
    }

    [Test]
    public async Task AddUserToGroceryList_ListDoesNotExist_ThrowsUnauthorized()
    {
        SetupList(null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.AddUserToGroceryListAsync(CreateListUserModel()));

        VerifyListUserNeverAdded();
    }

    [Test]
    public async Task DeleteUserFromGroceryList_UserOnList_ReturnsDeletedUser()
    {
        SetupList(CreateList());
        SetupListUser(CreateListUser());
        _listUserRepository.Setup(r => r.Delete(ListUserId)).ReturnsAsync(CreateListUser());

        var result = await _service.DeleteUserFromGroceryListAsync(CreateListUserModel(SharedUserId));

        AssertMatchesListUser(result);
        _listUserRepository.Verify(r => r.Delete(ListUserId), Times.Once);
    }

    [Test]
    public async Task DeleteUserFromGroceryList_UserNotOnList_ReturnsNull()
    {
        SetupList(CreateList());
        SetupListUser(null);

        var result = await _service.DeleteUserFromGroceryListAsync(CreateListUserModel(SharedUserId));

        Assert.That(result, Is.Null);
        VerifyListUserNeverDeleted();
    }

    [Test]
    public async Task DeleteUserFromGroceryList_CurrentUserIsNotOwner_ThrowsUnauthorized()
    {
        SetupCurrentUser(SharedUserId);
        SetupList(CreateList());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.DeleteUserFromGroceryListAsync(CreateListUserModel(SharedUserId)));

        VerifyListUserNeverDeleted();
    }

    [Test]
    public async Task DeleteUserFromGroceryList_ListDoesNotExist_ThrowsUnauthorized()
    {
        SetupList(null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _service.DeleteUserFromGroceryListAsync(CreateListUserModel(SharedUserId)));

        VerifyListUserNeverDeleted();
    }
}
