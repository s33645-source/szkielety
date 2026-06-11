using Microsoft.Data.SqlClient;
using WebApplication1.DTOs;
using WebApplication1.Exceptions;

namespace WebApplication1.Services;

public class DbService : IDbService
{
    private readonly string _connectionString;
    public DbService(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")?? string.Empty;
    }
    
    public async Task<List<GetVendorsDto>> GetVendors(string? name)
    {
        var query = """
                    SELECT v.Code,
                           v.Name  AS VendorName,
                           p.Id    AS ProductId,
                           p.Name  AS ProductName,
                           p.Description,
                           p.StickerPrice,
                           pt.Id   AS ProductTypeId,
                           pt.Name AS ProductTypeName,
                           m.Id    AS MakerId,
                           m.Name  AS MakerName,
                           vp.Amount,
                           vp.PricePerUnit
                    FROM Vendors v
                    JOIN VendorProducts vp ON vp.VendorCode = v.Code
                    JOIN Products p        ON p.Id = vp.ProductId
                    JOIN ProductTypes pt   ON pt.Id = p.ProductTypeId
                    JOIN Makers m          ON m.Id = p.MakerId
                    """;
        
        if (name != null) query += " where v.Name LIKE @name";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand();
        command.Connection = connection;
        command.CommandText = query;
        if (name != null) command.Parameters.AddWithValue("@name", $"%{name}%");
        
        await using var reader = await command.ExecuteReaderAsync();
        
        var codeOrdinal     = reader.GetOrdinal("Code");
        var vendorName      = reader.GetOrdinal("VendorName");
        var productId       = reader.GetOrdinal("ProductId");
        var productName     = reader.GetOrdinal("ProductName");
        var pDescription    = reader.GetOrdinal("Description");
        var pStickerPrice   = reader.GetOrdinal("StickerPrice");
        var productTypeId   = reader.GetOrdinal("ProductTypeId");
        var productTypeName = reader.GetOrdinal("ProductTypeName");
        var makerId         = reader.GetOrdinal("MakerId");
        var makerName       = reader.GetOrdinal("MakerName");
        var vpAmount        = reader.GetOrdinal("Amount");
        var vpPricePerUnit  = reader.GetOrdinal("PricePerUnit");
        
        var vendors=new List<GetVendorsDto>();
        while (await reader.ReadAsync())
        {
            var code=reader.GetOrdinal("Code");
            var vendor = vendors.FirstOrDefault(v => v.Code==reader.GetString(code));
            if (vendor is null)
            {
                vendor = new GetVendorsDto
                {
                    Code=reader.GetString(code),
                    Name = reader.GetString(vendorName),
                    Products = new List<GetProducts>()
                };
                vendors.Add(vendor);
            }
            vendor.Products.Add(new GetProducts
            {
                Id=reader.GetInt32(productId),
                Name=reader.GetString(productName),
                Description = reader.IsDBNull(pDescription) ? null : reader.GetString(pDescription),
                StickerPrice=reader.GetDecimal(pStickerPrice),
                ProductType = new ProductType
                {
                    Id=reader.GetInt32(productTypeId),
                    Name=reader.GetString(productTypeName)
                },
                Maker=new Maker
                {
                    Id=reader.GetInt32(makerId),
                    Name=reader.GetString(makerName)
                },
                VendorOffer = new VendorOffer
                {
                    Amount = reader.GetInt32(vpAmount),
                    PricePerUnit = reader.GetDecimal(vpPricePerUnit)
                }
            });
        }
        return vendors;
    }

    public async Task AddVendor(PostVendorDto vendor)
    {
        var postquery = """
                        insert vendors (Code, Name)
                        values (@code, @name)
                        """;
        var postproducts = """
                           insert vendorproducts (VendorCode, ProductId, Amount, PricePerUnit)
                           values (@code, @productId, @amount, @pricePerUnit)
                           """;
        var findVendor = """
                         SELECT 1 FROM VENDORS WHERE Code=@code
                         """;
        var findProduct = "SELECT 1 FROM PRODUCTS WHERE Id=@productId";
        
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = connection.BeginTransaction();
        await using var command = new SqlCommand();
        command.Connection = connection;
        command.Transaction = transaction as SqlTransaction;
        try
        {
            command.CommandText = findVendor;
            command.Parameters.AddWithValue("@code", vendor.Code);
            if(await command.ExecuteScalarAsync() is not null)throw new ConflictException("Vendor already exists");
            command.Parameters.Clear();
            command.CommandText = postquery;
            command.Parameters.AddWithValue("@code", vendor.Code);
            command.Parameters.AddWithValue("@name", vendor.Name);
            await command.ExecuteNonQueryAsync();
            
            if (vendor.Products != null)
            {
                foreach (var product in vendor.Products)
                {
                    command.CommandText = findProduct;
                    command.Parameters.Clear();
                    command.Parameters.AddWithValue("@productId", product.Id);
                    if(await command.ExecuteScalarAsync() is null)throw new NotFoundException("Product not found");
                    
                    command.CommandText = postproducts;
                    command.Parameters.Clear();
                    command.Parameters.AddWithValue("@productId", product.Id);
                    command.Parameters.AddWithValue("@code", vendor.Code);
                    command.Parameters.AddWithValue("@amount", product.Amount);
                    command.Parameters.AddWithValue("@pricePerUnit", product.PricePerUnit);
                    await command.ExecuteNonQueryAsync();
                }
                
                await transaction.CommitAsync();
            }
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}