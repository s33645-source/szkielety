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
    public async Task<GetMakersById> GetMakerById(int id)
    {
        var query = """
                    select m.Id as mId,
                    m.Name as mName,
                    p.Id as pId,
                    p.name as pName,
                    p.description as pDescription,
                    p.stickerprice as pStickerPrice,
                    pt.Id as ptId,
                    pt.Name as ptName,
                    v.Code as vCode,
                    v.Name as vName,
                    vp.Amount as vpAmount,
                    vp.PricePerUnit as vpPricePerUnit from makers m join Products p on p.MakerId=m.Id
                    join ProductTypes pt on pt.Id=p.ProductTypeId
                    join VendorProducts vp on vp.ProductId=p.Id
                    join Vendors v on v.Code=vp.VendorCode
                    where m.Id=@id
                    """;
        var isMaker="SELECT name FROM MAKERS WHERE Id=@id";
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand();
        command.Connection = connection;
        command.CommandText = isMaker;
        command.Parameters.AddWithValue("@id", id);
        var makerName=await command.ExecuteScalarAsync();
        if(makerName is null)throw new NotFoundException("Maker not found");
        command.Parameters.Clear();
        command.CommandText = query;
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync();
        var mName=reader.GetOrdinal("mName");
        var pId=reader.GetOrdinal("pId");
        var pName=reader.GetOrdinal("pName");
        var pDescription=reader.GetOrdinal("pDescription");
        var pStickerPrice=reader.GetOrdinal("pStickerPrice");
        var ptId=reader.GetOrdinal("ptId");
        var ptName=reader.GetOrdinal("ptName");
        var vCode=reader.GetOrdinal("vCode");
        var vName=reader.GetOrdinal("vName");
        var vpAmount=reader.GetOrdinal("vpAmount");
        var vpPricePerUnit=reader.GetOrdinal("vpPricePerUnit");
        
        
        var maker=new GetMakersById
        {
            Id=id,
            Name=(string)makerName,
            Products = new List<GetMakerProducts>()
        };
        while (await reader.ReadAsync())
        {
           var product=maker.Products.FirstOrDefault(p => p.Id==reader.GetInt32(pId));
           if (product is null)
           {
               product = new GetMakerProducts
               {
                   Id = reader.GetInt32(pId),
                   Name = reader.GetString(pName),
                   Description = reader.IsDBNull(pDescription) ? null : reader.GetString(pDescription),
                   StickerPrice = reader.GetDecimal(pStickerPrice),
                   ProductType = new ProductType
                   {
                       Id = reader.GetInt32(ptId),
                       Name = reader.GetString(ptName)
                   },
                   Vendors = new List<GetVendors>()
               };
               maker.Products.Add(product);
           }
                  product.Vendors.Add(new GetVendors
                   {
                       Code = reader.GetString(vCode),
                       Name = reader.GetString(vName),
                       Amount = reader.GetInt32(vpAmount),
                       PricePerUnit = reader.GetDecimal(vpPricePerUnit)
                   });
        }
        return maker;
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
        await using var transaction = await connection.BeginTransactionAsync();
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
            }
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateVendor(string code, PutVendorDto vendor)
    {
        var findVendor = "SELECT 1 FROM Vendors WHERE Code=@code";
        var updateVendor = """
                           update Vendors set Name=@name
                           where Code=@code
                           """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new SqlCommand();
        command.Connection = connection;
        command.Transaction = transaction as SqlTransaction;
        try
        {
            command.CommandText = findVendor;
            command.Parameters.AddWithValue("@code", code);
            if(await command.ExecuteScalarAsync() is null)throw new NotFoundException("Vendor not found");

            command.CommandText = updateVendor;
            command.Parameters.Clear();
            command.Parameters.AddWithValue("@code", code);
            command.Parameters.AddWithValue("@name", vendor.Name);
            await command.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteVendor(string code)
    {
        var findVendor = "SELECT 1 FROM Vendors WHERE Code=@code";
        var deleteOffers = "delete from VendorProducts where VendorCode=@code";
        var deleteVendor = "delete from Vendors where Code=@code";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = new SqlCommand();
        command.Connection = connection;
        command.Transaction = transaction as SqlTransaction;
        try
        {
            command.CommandText = findVendor;
            command.Parameters.AddWithValue("@code", code);
            if(await command.ExecuteScalarAsync() is null)throw new NotFoundException("Vendor not found");

            command.CommandText = deleteOffers;
            await command.ExecuteNonQueryAsync();

            command.CommandText = deleteVendor;
            await command.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}