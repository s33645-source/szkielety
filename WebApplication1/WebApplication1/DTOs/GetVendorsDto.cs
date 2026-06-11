namespace WebApplication1.DTOs;

public class GetVendorsDto
{
    public string Code { get; set; }
    public string Name { get; set; }
    public List<GetProducts> Products { get; set; }
    
}