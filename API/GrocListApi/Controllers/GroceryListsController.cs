using System.Net;
using GrocListApi.Core.ApiModels;
using GrocListApi.Core.Interfaces;
using GrocListApi.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrocListApi.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    public class GroceryListsController : Controller
    {
        private readonly IGroceryListService _groceryListService;

        public GroceryListsController(IGroceryListService groceryListService)
        {
            _groceryListService = groceryListService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAsync()
        {
            var all = await _groceryListService.GetAllAsync();
            return Ok(all.ToApiModels().ToList());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAsync(int id)
        {
            try
            {
                var groceryList = await _groceryListService.GetAsync(id);

                if (groceryList == null)
                    return NotFound();

                return Ok(groceryList.ToApiModel());
            }
            catch (UnauthorizedAccessException e)
            {
                return Unauthorized(e);
            }
        }

        [HttpPost]
        public async Task<IActionResult> PostAsync([FromBody] GroceryListModel groceryList)
        {
            try
            {
                var newList = await _groceryListService.AddAsync(groceryList.ToDomainModel());
                return Ok(newList.ToApiModel());
            }
            catch (UnauthorizedAccessException uae)
            {
                return Unauthorized(uae);
            }
            catch (Exception e)
            {
                ModelState.AddModelError("Post", e.Message);
                return BadRequest(ModelState);
            }
        }

        [HttpPut]
        public async Task<IActionResult> PutAsync([FromBody] GroceryListModel model)
        {
            try
            {
                var updated = await _groceryListService.UpdateAsync(model.ToDomainModel());

                return Ok(updated?.ToApiModel());
            }
            catch (UnauthorizedAccessException e)
            {
                return Unauthorized(e.Message);
            }
            catch (HttpRequestException e)
            {
                return e.StatusCode switch
                {
                    HttpStatusCode.NotFound => NotFound(e.Message),
                    HttpStatusCode.Conflict => Conflict(e.Message),
                    _ => BadRequest(e.Message)
                };
            }
            catch (Exception e)
            {
                ModelState.AddModelError("Put", e.Message);
                return BadRequest(ModelState);
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteAsync(int id)
        {
            try
            {
                var deleted = await _groceryListService.DeleteAsync(id);

                return Ok(deleted?.ToApiModel());
            }
            catch (UnauthorizedAccessException e)
            {
                return Unauthorized(e.Message);
            }
            catch (HttpRequestException e)
            {
                return e.StatusCode switch
                {
                    HttpStatusCode.NotFound => NotFound(e.Message),
                    HttpStatusCode.Conflict => Conflict(e.Message),
                    _ => BadRequest(e.Message)
                };
            }
            catch (Exception e)
            {
                ModelState.AddModelError("Delete", e.Message);
                return BadRequest(ModelState);
            }
        }

        [HttpGet("GetAllForUser")]
        public async Task<IActionResult> GetAllForUserAsync()
        {
            var lists = await _groceryListService.GetAllForUserAsync();
            return Ok(lists.Select(l => l.ToApiModel()));
        }

        [HttpGet("GetSuggestions")]
        public async Task<IActionResult> GetSuggestionsAsync([FromQuery] string text)
        {
            return Ok(await _groceryListService.GetSuggestionsAsync(text));
        }

        [HttpPost("AddUserToGroceryList")]
        public async Task<IActionResult> AddUserToGroceryListAsync([FromBody] GroceryListUserModel model)
        {
            try
            {
                return Ok(await _groceryListService.AddUserToGroceryListAsync(model));
            }
            catch (UnauthorizedAccessException e)
            {
                return Unauthorized(e.Message);
            }
            catch (HttpRequestException e)
            {
                return e.StatusCode switch
                {
                    HttpStatusCode.NotFound => NotFound(e.Message),
                    HttpStatusCode.Conflict => Conflict(e.Message),
                    _ => BadRequest(e.Message)
                };
            }
            catch (Exception e)
            {
                return BadRequest(e.Message);
            }
        }

        [HttpDelete("DeleteUserFromGroceryList")]
        public async Task<IActionResult> DeleteUserFromGroceryListAsync([FromBody] GroceryListUserModel model)
        {
            try
            {
                var result = await _groceryListService.DeleteUserFromGroceryListAsync(model);
                return Ok(result);
            }
            catch (UnauthorizedAccessException e)
            {
                return Unauthorized(e.Message);
            }
            catch (HttpRequestException e)
            {
                return e.StatusCode switch
                {
                    HttpStatusCode.NotFound => NotFound(e.Message),
                    HttpStatusCode.Conflict => Conflict(e.Message),
                    _ => BadRequest(e.Message)
                };
            }
            catch (Exception e)
            {
                return BadRequest(e.Message);
            }
        }
    }
}