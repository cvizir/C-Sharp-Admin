using Microsoft.EntityFrameworkCore;
using ProductManager.Data;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// 註冊 AppDbContext 並使用 SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// 1. 註冊 Cookie 驗證服務
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // 若未登入卻訪問受保護頁面，自動導向此路徑
        options.LoginPath = "/Account/Login";
        // 若權限不足的導向路徑
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8); // 設定 Token 過期時間
    });

// (API 串接) 1. 註冊 CORS 策略 (允許前端串接)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontendApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000") // 填入您前端框架的開發網址
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllersWithViews();

// (API 串接) 2. 註冊 Swagger 生成器
builder.Services.AddEndpointsApiExplorer();
// 找到這行： builder.Services.AddSwaggerGen(); 
// 並替換為以下完整設定：

builder.Services.AddSwaggerGen(options =>
{
    // 加入過濾器：告訴 Swagger 只處理帶有 [ApiController] 標籤的 Controller
    options.DocInclusionPredicate((docName, apiDesc) =>
    {
        // 檢查該路由的 Metadata 中是否有 ApiControllerAttribute
        return apiDesc.ActionDescriptor.EndpointMetadata
                      .OfType<Microsoft.AspNetCore.Mvc.ApiControllerAttribute>()
                      .Any();
    });
});


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ProductManager.Data.AppDbContext>();
    
    context.Database.Migrate(); // 自動套用遷移

    if (!context.Admins.Any())
    {
        // 初始 root 帳號
        context.Admins.Add(new ProductManager.Models.Admin
        {
            AdminCode = "ROOT0001",
            Account = "root",
            Name = "系統管理員",
            Password = BCrypt.Net.BCrypt.HashPassword("root"), // 密碼加密
            IsShow = 1,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        });
        context.SaveChanges();
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// (API 串接) 3. 在管線中啟用 Swagger (僅限開發環境)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => 
    {
        // 將預設路徑設為 /swagger
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ProductManager API V1");
    });
}

app.UseHttpsRedirection();
app.UseRouting();

// (API 串接) 4. 啟用 CORS (必須放在 UseRouting 之後，UseAuthorization 之前)
app.UseCors("AllowFrontendApp");

app.MapStaticAssets();


// 2. 啟用驗證與授權 (順序很重要，必須在 UseRouting 之後，UseAuthorization 之前)
app.UseAuthentication(); 
app.UseAuthorization();

// (API 串接) 5. 確保支援 API 路由對應
app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
