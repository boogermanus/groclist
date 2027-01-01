using System.Net;
using GrocListApi.Core.Interfaces;
using GrocListApi.Core.Models;

namespace GrocListApi.Core.Services
{
    public class GroceryListItemService : IGroceryListItemService
    {
        private readonly IGroceryListItemRepository _groceryListItemRepository;
        private readonly IGroceryListRepository _groceryListRepository;
        private readonly IGroceryListUserRepository _groceryListUserRepository;
        private readonly IUserService _userService;

        public GroceryListItemService(IGroceryListItemRepository groceryListItemRepository, IGroceryListRepository groceryListRepository,
            IGroceryListUserRepository groceryListUserRepository, IUserService userService)
        {
            _groceryListItemRepository = groceryListItemRepository;
            _groceryListRepository = groceryListRepository;
            _groceryListUserRepository = groceryListUserRepository;
            _userService = userService;
        }
        
        public async Task<IEnumerable<GroceryListItem>> GetAllAsync()
        {
            return await _groceryListItemRepository.GetAll();
        }

        public async Task<GroceryListItem?> GetAsync(int id)
        {
            var item = await _groceryListItemRepository.Get(id);

            if (item == null)
                return null;

            await GetAccessibleListAsync(item.GroceryListId);

            return item;
        }

        public async Task<GroceryListItem> AddAsync(GroceryListItem groceryListItem)
        {
            await GetAccessibleListAsync(groceryListItem.GroceryListId);

            groceryListItem.IsCollected = false;
            return await _groceryListItemRepository.Add(groceryListItem);
        }

        public async Task<GroceryListItem?> UpdateAsync(GroceryListItem groceryListItem)
        {
            var item = await _groceryListItemRepository.Get(groceryListItem.Id);

            if (item == null)
                throw new HttpRequestException($"Grocery list item {groceryListItem.Id} not found", null, HttpStatusCode.NotFound);
            
            var list = await GetAccessibleListAsync(item.GroceryListId);

            if(list.IsComplete)
                throw new HttpRequestException(
                    $"Grocery list item {groceryListItem.Id} cannot be updated because grocery list is complete", null,
                    HttpStatusCode.Conflict);
            
            // moving an item also requires access to the list it is moved to
            if (groceryListItem.GroceryListId != item.GroceryListId)
                await GetAccessibleListAsync(groceryListItem.GroceryListId);

            var result = await _groceryListItemRepository.Update(groceryListItem);

            return result;
        }
        
        public async Task<GroceryListItem?> DeleteAsync(int id)
        {
            var item = await _groceryListItemRepository.Get(id);

            if (item == null)
                throw new HttpRequestException($"Grocery list item {id} not found", null, HttpStatusCode.NotFound);

            var list = await GetAccessibleListAsync(item.GroceryListId);

            if(list.IsComplete)
                throw new HttpRequestException(
                    $"Grocery list item {id} cannot be deleted because grocery list is complete", null,
                    HttpStatusCode.Conflict);

            var result = await _groceryListItemRepository.Delete(id);

            return result;
        }
        
        public async Task<IEnumerable<string?>> GetSuggestionsAsync(string query)
        {
            return await _groceryListItemRepository.GetSuggestions(query);
        }

        private async Task<GroceryList> GetAccessibleListAsync(int groceryListId)
        {
            var list = await _groceryListRepository.Get(groceryListId);

            if (list == null)
                throw new HttpRequestException($"Grocery list {groceryListId} not found", null, HttpStatusCode.NotFound);

            var userId = _userService.CurrentUserId;

            if (list.UserId != userId &&
                await _groceryListUserRepository.GetForGroceryListAndUser(groceryListId, userId) == null)
                throw new UnauthorizedAccessException();

            return list;
        }
    }
}