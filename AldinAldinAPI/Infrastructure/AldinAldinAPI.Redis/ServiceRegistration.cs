using AldinAldinAPI.Application.Abstractions.Cart;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace AldinAldinAPI.Redis;

// ============================================================================================
// REDIS NEDİR, BU PROJEDE NE İŞE YARAR?
// --------------------------------------------------------------------------------------------
// Redis, verileri bellekte (RAM) tutan çok hızlı bir anahtar-değer veritabanıdır.
// Bu projede YALNIZCA SEPET için kullanılır. Neden sepet?
//   - Sepet çok sık değişir (ekle, adet artır, sil); her tıklamada PostgreSQL'e yazmak gereksiz yük olur.
//   - Sepet geçici veridir: kaybolursa felaket değildir, sipariş verilince zaten silinir.
//   - Redis anahtara "son kullanma süresi" (TTL) koyabilir: 30 gün dokunulmayan sepet kendiliğinden silinir,
//     temizlik işi yazmaya gerek kalmaz.
//
// Kalıcı ve önemli veriler (ürün, sipariş, favori, kullanıcı...) PostgreSQL'dedir.
// Sepette yalnızca "hangi teklif, hangi renk, kaç adet" tutulur; fiyat, ad, stok gibi bilgiler her okumada
// PostgreSQL'den güncel olarak alınır (bkz. Application/Features/Cart/CartService.BuildAsync).
//
// Katmanlar:
//   Application  -> ICartStore arayüzü (Redis'i bilmez)
//   Bu proje     -> RedisCartStore (ICartStore'un Redis ile gerçeklenmesi)
//   Program.cs   -> builder.Services.AddRedisServices(configuration)
// Redis yerine başka bir depo (ör. PostgreSQL tablosu) kullanılmak istenirse yalnızca ICartStore'un yeni bir
// gerçeklemesi yazılır; sepet handler'larında değişiklik gerekmez.
// ============================================================================================
public static class ServiceRegistration
{
    public static IServiceCollection AddRedisServices(this IServiceCollection services, IConfiguration configuration)
    {
        // appsettings.json -> "Redis": { ConnectionString, KeyPrefix, CartTtlDays }
        var section = configuration.GetSection(RedisOptions.SectionName);
        services.Configure<RedisOptions>(section);          // IOptions<RedisOptions> olarak enjekte edilebilsin
        var options = section.Get<RedisOptions>() ?? new RedisOptions();

        // tek bağlantı tüm uygulama boyunca paylaşılır; Redis kapalıyken de API açılır ve arka planda yeniden bağlanır
        // (ConnectionMultiplexer pahalı bir nesnedir ve thread-safe'tir: istek başına açılmaz, Singleton tutulur)
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var config = ConfigurationOptions.Parse(options.ConnectionString);
            config.AbortOnConnectFail = false;  // ilk bağlantı başarısızsa uygulamayı çökertme, denemeye devam et
            config.ConnectTimeout = 3000;       // ms: Redis yanıt vermezse kullanıcıyı uzun süre bekletme,
            config.SyncTimeout = 3000;          //     3 sn sonra hata ver (RedisCartStore bunu 503'e çevirir)
            config.AsyncTimeout = 3000;
            return ConnectionMultiplexer.Connect(config);
        });

        // Singleton: RedisCartStore durum tutmaz, yalnızca paylaşılan bağlantıyı kullanır
        services.AddSingleton<ICartStore, RedisCartStore>();
        return services;
    }
}
