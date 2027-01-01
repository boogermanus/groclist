using System.Net;
using GrocListApi.Core.ApiModels;
using GrocListApi.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GrocListApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GroceryListItemController : Controller
    {
        private readonly IGroceryListItemService _groceryListItemService;

        public GroceryListItemController(IGroceryListItemService groceryListItemService)
        {
            _groceryListItemService = groceryListItemService;
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var item = await _groceryListItemService.Get(id);

            if (item == null)
                return NotFound();

            return Ok(item.ToApiModel());
        }

        [AllowAnonymous]
        [HttpGet("GetSuggestions")]
        public async Task<IActionResult> GetSuggestions([FromQuery] string text)
        {
            var suggestions = await _groceryListItemService.GetSuggestions(text);

            return Ok(suggestions);
        }

        [HttpPost]
        public async Task<IActionResult> Post([FromBody] GroceryListItemModel model)
        {
            try
            {
                var newItem = await _groceryListItemService.Add(model.ToDomainModel());
                return Ok(newItem.ToApiModel());
            }
            catch (Exception e)
            {
                ModelState.AddModelError("Post", e.Message);
                return BadRequest(ModelState);
            }
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody]GroceryListItemModel model)
        {
            try
            {

                var updated = await _groceryListItemService.Update(model.ToDomainModel());

                return Ok(updated?.ToApiModel());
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
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var deleted = await _groceryListItemService.Delete(id);

                return Ok(deleted?.ToApiModel());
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