using Microsoft.AspNetCore.Mvc;
using ConcurrencyShowcase.API.Data;
using ConcurrencyShowcase.API.Entities;
using StackExchange.Redis;

namespace ConcurrencyShowcase.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IDatabase _redis;
    private static readonly SemaphoreSlim _mutex = new SemaphoreSlim(1, 1);

    public TicketsController(AppDbContext db, IConnectionMultiplexer redisConnection)
    {
        _db = db;
        _redis = redisConnection.GetDatabase();
    }

    /// <summary>
    /// 階段 2：非同步單機鎖
    /// </summary>
    [HttpPost("book-async-lock")]
    public async Task<IActionResult> BookAsyncLock([FromBody] BookRequest request)
    {
        await _mutex.WaitAsync();
        try
        {
            var product = await _db.Products.FindAsync(request.ProductId);
            if (product == null || product.Stock <= 0) return BadRequest("商品已售罄或不存在");

            await Task.Delay(50);
            product.Stock -= 1;

            var order = new ConcurrencyShowcase.API.Entities.Order { ProductId = request.ProductId, UserId = request.UserId };
            await _db.Orders.AddAsync(order);
            await _db.SaveChangesAsync();

            return Ok(new { Message = "搶購成功(單機鎖)", OrderId = order.Id });
        }
        finally
        {
            _mutex.Release();
        }
    }

    /// <summary>
    /// 階段 3：Redis 分佈式鎖
    /// </summary>
    [HttpPost("book-redis-lock")]
    public async Task<IActionResult> BookRedisLock([FromBody] BookRequest request)
    {
        string lockKey = $"lock:product:{request.ProductId}";
        string lockValue = Guid.NewGuid().ToString();
        TimeSpan expiry = TimeSpan.FromSeconds(5);
        bool isLocked = false;

        while (!isLocked)
        {
            isLocked = await _redis.LockTakeAsync(lockKey, lockValue, expiry);
            if (!isLocked) await Task.Delay(10);
        }

        try
        {
            var product = await _db.Products.FindAsync(request.ProductId);
            if (product == null || product.Stock <= 0) return BadRequest("商品已售罄或不存在");

            await Task.Delay(50);
            product.Stock -= 1;

            var order = new ConcurrencyShowcase.API.Entities.Order { ProductId = request.ProductId, UserId = request.UserId };
            await _db.Orders.AddAsync(order);
            await _db.SaveChangesAsync();

            return Ok(new { Message = "搶購成功(Redis鎖)", OrderId = order.Id });
        }
        finally
        {
            await _redis.LockReleaseAsync(lockKey, lockValue);
        }
    }
}

public record BookRequest(int ProductId, string UserId);