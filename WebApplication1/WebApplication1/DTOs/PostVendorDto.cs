namespace WebApplication1.DTOs;

public class PostVendorDto
{
    public string Code { get; set; }
    public string Name { get; set; }
    public List<PostProducts>? Products { get; set; }
    
    
}

public class PostProducts
{
    public int Id { get; set; }
    public int Amount { get; set; }
    public decimal PricePerUnit { get; set; }
}