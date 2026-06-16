using Microsoft.EntityFrameworkCore;
using ConcurrencyShowcase.API.Data;
using ConcurrencyShowcase.API.Entities;
using StackExchange.Redis;
using Scalar.AspNetCore; // 引入 Scalar 命名空間

var builder = WebApplication.CreateBuilder(args);

// 1. 註冊 PostgreSQL DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. 註冊 Redis 聯絡工具
var redisConnectionString = builder.Configuration.GetConnectionString("RedisConnection");
builder.Services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConnectionString));

// 3. 註冊控制器與微軟內建的 OpenAPI 服務
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

// 4. 自動移轉資料庫並初始化資料
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated(); // 如果資料庫不存在就建立

    if (!db.Products.Any())
    {
        db.Products.Add(new Product { Id = 1, Name = "iPhone 15 Pro", Stock = 1 });
        db.SaveChanges();
    }
}

// 5. 在開發環境啟用 OpenAPI 文件與 Scalar 網頁介面
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();            // 生成 /openapi/v1.json
    app.MapScalarApiReference(); // 啟用 Scalar 網頁 (網址：/scalar/v1)
}

app.UseAuthorization();
app.MapControllers();
app.Run();