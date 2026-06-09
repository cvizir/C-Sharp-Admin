// Controllers/Api/ProductsApiController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductManager.Data;
using ProductManager.DTOs;
using ProductManager.Models;

namespace ProductManager.Controllers.Api
{
    // 設定 API 路由前綴為 /api/products
    [Route("api/products")]
    [ApiController]
    public class ProductsApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ProductsApiController(AppDbContext context)
        {
            _context = context;
        }

        // 1. 取得產品列表 (GET /api/products)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductResponseDto>>> GetProducts()
        {
            var products = await _context.Products
                .Include(p => p.Images)
                .Select(p => new ProductResponseDto
                {
                    ProductCode = p.ProductCode,
                    Name = p.Name,
                    Price = p.Price,
                    Description = p.Description,
                    ImagePaths = p.Images.Select(img => img.ImagePath).ToList(),
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            return Ok(products);
        }

        // 2. 取得單一產品 (GET /api/products/{productCode})
        [HttpGet("{productCode}")]
        public async Task<ActionResult<ProductResponseDto>> GetProduct(string productCode)
        {
            var product = await _context.Products
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.ProductCode == productCode);

            if (product == null) return NotFound(new { Message = "找不到該產品" });

            return Ok(new ProductResponseDto
            {
                ProductCode = product.ProductCode,
                Name = product.Name,
                Price = product.Price,
                Description = product.Description,
                ImagePaths = product.Images.Select(img => img.ImagePath).ToList(),
                CreatedAt = product.CreatedAt
            });
        }

        // 3. 新增產品 (POST /api/products)
        [HttpPost]
        public async Task<ActionResult<ProductResponseDto>> CreateProduct([FromBody] ProductRequestDto dto)
        {
            // 產生唯一編碼
            string code;
            do { code = Utils.CodeGenerator.Generate(8); } 
            while (await _context.Products.AnyAsync(p => p.ProductCode == code));

            var product = new Product
            {
                ProductCode = code,
                Name = dto.Name,
                Price = dto.Price,
                Description = dto.Description,
                CreatedAt = DateTime.Now
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // 回傳 201 Created 與新資源網址
            return CreatedAtAction(nameof(GetProduct), new { productCode = product.ProductCode }, new { Message = "新增成功", ProductCode = product.ProductCode });
        }

        // 4. 更新產品 (PUT /api/products/{productCode})
        [HttpPut("{productCode}")]
        public async Task<IActionResult> UpdateProduct(string productCode, [FromBody] ProductRequestDto dto)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.ProductCode == productCode);
            if (product == null) return NotFound(new { Message = "找不到該產品" });

            product.Name = dto.Name;
            product.Price = dto.Price;
            product.Description = dto.Description;

            await _context.SaveChangesAsync();

            return Ok(new { Message = "更新成功" });
        }

        // 5. 刪除產品 (DELETE /api/products/{productCode})
        [HttpDelete("{productCode}")]
        public async Task<IActionResult> DeleteProduct(string productCode)
        {
            var product = await _context.Products
                .Include(p => p.Images) // 包含圖片以一併處理實體檔案刪除
                .FirstOrDefaultAsync(p => p.ProductCode == productCode);
                
            if (product == null) return NotFound(new { Message = "找不到該產品" });

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "刪除成功" });
        }
    }
}