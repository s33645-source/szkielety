using Microsoft.AspNetCore.Mvc;
using WebApplication1.Exceptions;
using WebApplication1.Services;

[Route("api/[controller]")]
[ApiController]
public class MakersController : ControllerBase
{
    private readonly IDbService _dbService;
    public MakersController(IDbService dbService)
    {
        _dbService = dbService;
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetMakerById(int id)
    {
        try
        {
            var maker = await _dbService.GetMakerById(id);
            return Ok(maker);
        }
        catch (NotFoundException e)
        {
            return NotFound(e.Message);
        }
    }
}