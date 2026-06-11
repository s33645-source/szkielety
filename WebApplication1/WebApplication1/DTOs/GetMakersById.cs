namespace WebApplication1.DTOs;

public class GetMakersById
{
    public int Id { get; set; }
    public string Name { get; set; }
    public List<GetMakerProducts> Products { get; set; }
}

public class GetMakerProducts
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public decimal StickerPrice { get; set; }
    public ProductType ProductType { get; set; }
    public List<GetVendors> Vendors { get; set; }
}

public class GetVendors
{
    public string Code { get; set; }
    public string Name { get; set; }
    public int Amount { get; set; }
    public decimal PricePerUnit { get; set; }
}