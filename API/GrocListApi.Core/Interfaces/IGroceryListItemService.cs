using System.Collections.Generic;
using System.Threading.Tasks;
using GrocListApi.Core.Models;

namespace GrocListApi.Core.Interfaces
{
    public interface IGroceryListItemService
    {
        Task<IEnumerable<GroceryListItem>> GetAllAsync();
        Task<GroceryListItem?> GetAsync(int id);
        Task<GroceryListItem> AddAsync(GroceryListItem groceryListItem);
        Task<GroceryListItem?> UpdateAsync(GroceryListItem groceryListItem);
        Task<GroceryListItem?> DeleteAsync(int id);
        Task<IEnumerable<string?>> GetSuggestionsAsync(string query);
    }
}