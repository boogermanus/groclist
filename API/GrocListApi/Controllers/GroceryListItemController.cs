using System.Net;
using GrocListApi.Core.ApiModels;
using GrocListApi.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrocListApi.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    public class GroceryListItemController : Controller
    {
        private readonly IGroceryListItemService _groceryListItemService;

        public GroceryListItemController(IGroceryListItemService groceryListItemService)
        {
            _groceryListItemService = groceryListItemService;
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetAsync(int id)
        {
            try
            {
                var item = await _groceryListItemService.GetAsync(id);

                if (item == null)
                    return NotFound();

                return Ok(item.ToApiModel());
            }
            catch (UnauthorizedAccessException e)
            {
                return Unauthorized(e.Message);
            }
        }

        [HttpGet("GetSuggestions")]
        public async Task<IActionResult> GetSuggestionsAsync([FromQuery] string text)
        {
            var suggestions = await _groceryListItemService.GetSuggestionsAsync(text);

            return Ok(suggestions);
        }

        [HttpPost]
        public async Task<IActionResult> PostAsync([FromBody] GroceryListItemModel model)
        {
            try
            {
                var newItem = await _groceryListItemService.AddAsync(model.ToDomainModel());
                return Ok(newItem.ToApiModel());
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
                    _ => BadRequest(e.Message)
                };
            }
            catch (Exception e)
            {
                ModelState.AddModelError("Post", e.Message);
                return BadRequest(ModelState);
            }
        }

        [HttpPut]
        public async Task<IActionResult> PutAsync([FromBody]GroceryListItemModel model)
        {
            try
            {

                var updated = await _groceryListItemService.UpdateAsync(model.ToDomainModel());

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
                var deleted = await _groceryListItemService.DeleteAsync(id);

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
    }
}