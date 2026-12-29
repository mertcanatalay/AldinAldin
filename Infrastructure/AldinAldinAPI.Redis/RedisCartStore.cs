using AldinAldinAPI.Application.Abstractions.Cart;
using AldinAldinAPI.Application.Exceptions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AldinAldinAPI.Redis;

/// Sepet = Redis hash'i:  {prefix}cart:{userId}  ->  { "{listingId}:{color}": adet }  (eski satırlarda listingId = productId; geçişte teklif Id = ürün Id)
///
/// Redis'teki görünümü (redis-cli: HGETALL aldinaldin:cart:3f2a...):
///   anahtar : aldinaldin:cart:3f2a9c...           -> her kullanıcının tek bir sepet anahtarı var
///   alanlar : "8b1d...:"        = 2                 -> renksiz ürün, 2 adet
///             "c47e...:Siyah"   = 1                 -> aynı teklifin farklı rengi ayrı satır olur
///
/// Hash seçilmesinin nedeni: tek bir satırın adedi, sepetin tamamını okuyup yazmadan (HINCRBY / HSET / HDEL)
/// değiştirilebilir; iki sekmeden aynı anda ekleme yapılsa bile adetler kaybolmaz.
///
/// Kullananlar: Application/Features/Cart/CartService ve Cart/Commands/* (ekle, güncelle, sil, temizle, birleştir),
/// Orders/Commands/CreateOrder (sipariş verilince sepet temizlenir).
public class RedisCartStore(IConnectionMultiplexer redis, IOptions<RedisOptions> options) : ICartStore
{
    private readonly RedisOptions _o = options.Value;
    private IDatabase Db => redis.GetDatabase();
    private TimeSpan Ttl => TimeSpan.FromDays(_o.CartTtlDays);

    // "aldinaldin:cart:<userId>"  (N formatı: tiresiz Guid)
    private RedisKey Key(Guid userId) => $"{_o.KeyPrefix}cart:{userId:N}";
    // "<listingId>:<renk>"  (renk yoksa iki noktadan sonrası boş kalır)
    private static RedisValue Field(Guid listingId, string? color) => $"{listingId:N}:{color}";

    /// Sepetin tüm satırları (HGETALL). Bozuk / sıfır adetli satırlar atlanır.
    public Task<IReadOnlyList<CartEntry>> GetAsync(Guid userId, CancellationToken ct = default) => Run(async () =>
    {
        var entries = await Db.HashGetAllAsync(Key(userId));
        return (IReadOnlyList<CartEntry>)entries.Select(Parse).OfType<CartEntry>().ToList();
    });

    /// Sepete ekleme: adedi delta kadar artırır (satır yoksa oluşturur) ve süreyi yeniler.
    /// Transaction (MULTI/EXEC): artırma ve süre yenileme birlikte uygulanır, arada başka komut girmez.
    public Task<int> IncrementAsync(Guid userId, Guid listingId, string? color, int delta, CancellationToken ct = default) => Run(async () =>
    {
        var key = Key(userId);
        var tx = Db.CreateTransaction();
        var total = tx.HashIncrementAsync(key, Field(listingId, color), delta);   // HINCRBY
        _ = tx.KeyExpireAsync(key, Ttl);                                          // EXPIRE: her değişiklikte 30 gün yeniden başlar
        await tx.ExecuteAsync();
        return (int)await total;                                                  // yeni adet (stok kontrolü için CartService kullanır)
    });

    /// Adedi doğrudan ayarlar (sepet sayfasındaki +/-). 0 veya altı satırı siler.
    public Task SetQuantityAsync(Guid userId, Guid listingId, string? color, int quantity, CancellationToken ct = default) => Run(async () =>
    {
        if (quantity <= 0) { await Db.HashDeleteAsync(Key(userId), Field(listingId, color)); return true; }
        var key = Key(userId);
        var tx = Db.CreateTransaction();
        _ = tx.HashSetAsync(key, Field(listingId, color), quantity);   // HSET
        _ = tx.KeyExpireAsync(key, Ttl);
        await tx.ExecuteAsync();
        return true;
    });

    /// Tek satırı siler (HDEL)
    public Task RemoveAsync(Guid userId, Guid listingId, string? color, CancellationToken ct = default) =>
        Run(() => Db.HashDeleteAsync(Key(userId), Field(listingId, color)));

    /// Sepeti tamamen siler (DEL): "Sepeti boşalt" ve sipariş verildikten sonra
    public Task ClearAsync(Guid userId, CancellationToken ct = default) => Run(() => Db.KeyDeleteAsync(Key(userId)));

    /// "8b1d...:Siyah" = 1  ->  CartEntry(ListingId, "Siyah", 1). Okunamayan satır null döner ve atlanır.
    private static CartEntry? Parse(HashEntry e)
    {
        var field = e.Name.ToString();
        var sep = field.IndexOf(':');
        if (sep < 0 || !Guid.TryParse(field[..sep], out var id) || !e.Value.TryParse(out int qty) || qty <= 0) return null;
        var color = field[(sep + 1)..];
        return new CartEntry(id, color.Length == 0 ? null : color, qty);
    }

    /// Redis'e ulaşılamazsa uygulama hatası (503) olarak yansıt
    /// (ExceptionMiddleware bunu { message } JSON'una çevirir; kullanıcı "Sepet servisine ulaşılamıyor" mesajını görür.
    /// Sepet dışındaki her şey PostgreSQL'de olduğu için Redis kapalıyken de site çalışmaya devam eder.)
    private static async Task<T> Run<T>(Func<Task<T>> action)
    {
        try { return await action(); }
        catch (Exception ex) when (ex is RedisConnectionException or RedisTimeoutException)
        {
            throw new ServiceUnavailableException("Sepet servisine şu an ulaşılamıyor, lütfen biraz sonra tekrar deneyin.");
        }
    }
}
