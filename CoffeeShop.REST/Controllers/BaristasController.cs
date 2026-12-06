using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CoffeeShop.Infrastructure.Services;
using CoffeeShop.REST.Models;
using DbBarista = CoffeeShop.Infrastructure.Models.BaristaModel;

namespace CoffeeShop.REST.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class BaristasController : ControllerBase
{
    private readonly ICrudServiceAsync<DbBarista> _baristaService;

    public BaristasController(ICrudServiceAsync<DbBarista> baristaService)
    {
        _baristaService = baristaService;
    }

    [Authorize]
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<BaristaModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<BaristaModel>>> GetAll([FromQuery] int? page = null, [FromQuery] int? amount = null)
    {
        if (page.HasValue || amount.HasValue)
        {
            int pageNumber = page ?? 1;
            int pageSize = amount ?? 10;

            if (pageNumber < 1 || pageSize <= 0)
            {
                return BadRequest(new { message = "Номер сторінки має бути >= 1, а кількість елементів > 0." });
            }

            var pagedEntities = await _baristaService.ReadAllAsync(pageNumber, pageSize);
            return Ok(pagedEntities.Select(b => b.ToDto()));
        }

        var entities = await _baristaService.ReadAllAsync();
        return Ok(entities.Select(b => b.ToDto()));
    }

    [Authorize(Roles = "Admin,Barista")]
    [HttpGet("{id:int}", Name = "GetBaristaById")]
    [ProducesResponseType(typeof(BaristaModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaristaModel>> GetById(int id)
    {
        var entity = await _baristaService.ReadAsync(id);
        if (entity == null)
        {
            return NotFound(new { message = $"Бариста з ID {id} не знайдений." });
        }

        return Ok(entity.ToDto());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ProducesResponseType(typeof(BaristaModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BaristaModel>> Create([FromBody] CreateBaristaModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var entity = model.ToEntity();
        bool created = await _baristaService.CreateAsync(entity);

        if (!created)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Помилка при створенні бариста у БД." });
        }

        var dto = entity.ToDto();
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BaristaModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BaristaModel>> Update(int id, [FromBody] UpdateBaristaModel model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var existingEntity = await _baristaService.ReadAsync(id);
        if (existingEntity == null)
        {
            return NotFound(new { message = $"Бариста з ID {id} не знайдений для оновлення." });
        }

        model.UpdateEntity(existingEntity);
        bool updated = await _baristaService.UpdateAsync(existingEntity);

        if (!updated)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Помилка при збереженні оновлень бариста." });
        }

        return Ok(existingEntity.ToDto());
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var existingEntity = await _baristaService.ReadAsync(id);
        if (existingEntity == null)
        {
            return NotFound(new { message = $"Бариста з ID {id} не знайдений для видалення." });
        }

        bool deleted = await _baristaService.RemoveAsync(existingEntity);
        if (!deleted)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Помилка при видаленні бариста з БД." });
        }

        return NoContent();
    }
}
