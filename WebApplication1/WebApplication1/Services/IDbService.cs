using WebApplication1.DTOs;

namespace WebApplication1.Services;

public interface IDbService
{
    public Task<List<GetVendorsDto>> GetVendors(string? name);
    public Task AddVendor(PostVendorDto vendor);
}