// DTOs/ProductDto.cs
using System.ComponentModel.DataAnnotations;

namespace ProductManager.DTOs
{
    // 1. 用於 API 回傳資料 (隱藏了內部 Id，只暴露需要的欄位與圖片路徑)
    public class ProductResponseDto
    {
        public string ProductCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public List<string> ImagePaths { get; set; } = new List<string>();
        public DateTime CreatedAt { get; set; }
    }

    // 2. 用於 API 接收新增/修改資料 (純 JSON 傳輸，暫不包含實體圖片上傳)
    public class ProductRequestDto
    {
        [Required(ErrorMessage = "產品名稱為必填")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "價格為必填")]
        [Range(0, double.MaxValue, ErrorMessage = "價格不能為負數")]
        public decimal Price { get; set; }

        public string? Description { get; set; }
    }
}