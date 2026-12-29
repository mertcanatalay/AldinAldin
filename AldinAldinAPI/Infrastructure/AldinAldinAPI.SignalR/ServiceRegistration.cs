using AldinAldinAPI.Application.Abstractions.Realtime;
using AldinAldinAPI.SignalR.Hubs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AldinAldinAPI.SignalR;

// ============================================================================================
// SignalR NEDİR, BU PROJEDE NE İŞE YARAR?
// --------------------------------------------------------------------------------------------
// Normal HTTP'de istemci sorar, sunucu cevaplar; sunucu kendiliğinden istemciye bir şey gönderemez.
// SignalR, istemci ile sunucu arasında açık kalan bir bağlantı (çoğunlukla WebSocket) kurar.
// Böylece sunucu, sayfa yenilenmeden istemciye "olay" gönderebilir.
//
// Bu projede SignalR yalnızca SUNUCU -> İSTEMCİ yönünde kullanılır (istemci hub'a metot çağırmaz):
//   - "notification"  : yeni bildirim (satıcıya yeni sipariş, alıcıya iade sonucu...) -> zil ikonu anında güncellenir
//   - "orderUpdated"  : alıcının sipariş durumu değişti (ör. Kargoda) -> Siparişlerim, sipariş detayı ve kargo takibi yenilenir
//   - "cartChanged"   : sepet başka bir cihazda/sekmede değişti -> web ve mobilde sepet eşitlenir
//
// Akış (uçtan uca):
//   1) İstemci (UI: src/context/RealtimeContext.tsx, mobil: src/lib/realtime.ts) giriş yaptıktan sonra
//      "/hubs/app?access_token=<JWT>" adresine bağlanır.
//   2) Program.cs'teki JwtBearerEvents.OnMessageReceived, bu yoldaki isteklerde token'ı query'den okur
//      (WebSocket isteğinde Authorization başlığı gönderilemediği için).
//   3) Token doğrulanınca SignalR bağlantıyı kullanıcının Id'si (JWT NameIdentifier) ile eşleştirir.
//      Aynı kullanıcının web + mobil + birden çok sekmesi aynı "kullanıcıya" bağlı birden çok bağlantı olur.
//   4) İş kodu (handler'lar) yalnızca IRealtimeNotifier arayüzünü bilir; SignalRRealtimeNotifier
//      olayı Clients.User(userId) ile o kullanıcının TÜM açık bağlantılarına gönderir.
// ============================================================================================
public static class ServiceRegistration
{
    /// Hub'ın adresi; JWT, WebSocket isteğinde ?access_token= ile bu yolda okunur
    /// (Program.cs -> JwtBearerEvents.OnMessageReceived aynı sabiti kullanır, yol tek yerden yönetilir)
    public const string HubPath = "/hubs/app";

    /// Program.cs: builder.Services.AddSignalRServices()
    public static IServiceCollection AddSignalRServices(this IServiceCollection services)
    {
        // SignalR altyapısı (bağlantı yönetimi, JSON protokolü, WebSocket / SSE / long-polling yedekleri)
        // birden fazla API sunucusu olursa: .AddStackExchangeRedis(...) ile Redis backplane eklenir
        // (backplane olmadan A sunucusundaki olay, B sunucusuna bağlı kullanıcıya ulaşmaz)
        services.AddSignalR();

        // Application katmanındaki IRealtimeNotifier arayüzünün SignalR ile gerçeklenmesi.
        // Singleton: IHubContext zaten thread-safe ve uygulama boyunca tek; her istekte yeniden oluşturmaya gerek yok.
        services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();
        return services;
    }

    /// Program.cs: app.MapSignalRHubs()  -> hub'ı HubPath adresinde yayına açar
    public static IEndpointRouteBuilder MapSignalRHubs(this IEndpointRouteBuilder app)
    {
        app.MapHub<AppHub>(HubPath);
        return app;
    }
}
