using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.DTOs;
using WebApplication1.Exceptions;
using WebApplication1.Services;

namespace WebApplication1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VendorsController : ControllerBase
    {
        private readonly IDbService _dbService;
        public VendorsController(IDbService dbService)
        {
            _dbService = dbService;
        }

        [HttpGet]
        public async Task<IActionResult> Get([FromQuery]string? name)
        {
            try
            {
                var result = await _dbService.GetVendors(name);
                return Ok(result);
            }
            catch (NotFoundException e)
            {
                return NotFound(e.Message);
            }
        }
        

        [HttpPost]
        public async Task<IActionResult> postVendor(PostVendorDto vendor)
        {
            try
            {
                await _dbService.AddVendor(vendor);
                return Created($"/api/vendors/{vendor.Code}", vendor);
            }
            catch (NotFoundException e)
            {
                return NotFound(e.Message);
            }
            catch (ConflictException e)
            {
                return Conflict(e.Message);
            }
        }

        [HttpPut("{code}")]
        public async Task<IActionResult> PutVendor(string code, PutVendorDto vendor)
        {
            try
            {
                await _dbService.UpdateVendor(code, vendor);
                return NoContent();
            }
            catch (NotFoundException e)
            {
                return NotFound(e.Message);
            }
        }

        [HttpDelete("{code}")]
        public async Task<IActionResult> DeleteVendor(string code)
        {
            try
            {
                await _dbService.DeleteVendor(code);
                return NoContent();
            }
            catch (NotFoundException e)
            {
                return NotFound(e.Message);
            }
        }
    }
}
