namespace WebApplication1.DTOs;

public class GetProducts
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public decimal StickerPrice { get; set; }
    public ProductType ProductType { get; set; }
    public Maker Maker { get; set; }
    public VendorOffer VendorOffer { get; set; }
    
}