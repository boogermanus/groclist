using System.Collections.Generic;
using System.Threading.Tasks;
using GrocListApi.Core.ApiModels;
using GrocListApi.Core.Models;

namespace GrocListApi.Core.Interfaces
{
    public interface IGroceryListService
    {
        Task<IEnumerable<GroceryList>> GetAllAsync();
        Task<GroceryList?> GetByIdAsync(int id);
        Task<GroceryList> AddAsync(GroceryList groceryList);
        Task<GroceryList?> UpdateAsync(GroceryList groceryList);
        Task<GroceryList?> DeleteAsync(int id);
        Task<IEnumerable<GroceryList>> GetAllForUserAsync();
        Task<IEnumerable<string?>> GetSuggestionsAsync(string text);
        Task<GroceryListUserModel> AddUserToGroceryListAsync(GroceryListUserModel model);
        Task<GroceryListUserModel?> DeleteUserFromGroceryListAsync(GroceryListUserModel model);
        Task<GroceryList?> GetAsync(int id);

    }
}