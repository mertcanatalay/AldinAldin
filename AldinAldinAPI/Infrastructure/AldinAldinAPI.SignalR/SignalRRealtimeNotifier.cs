using AldinAldinAPI.Application.Abstractions.Realtime;
using AldinAldinAPI.Application.DTOs;
using AldinAldinAPI.Application.Features.Cart;
using AldinAldinAPI.SignalR.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace AldinAldinAPI.SignalR;

/// IRealtimeNotifier'ın SignalR ile gerçeklenmesi.
/// Application katmanı SignalR'ı tanımaz; yalnızca "kullanıcıya şu olayı bildir" der, gönderimi bu sınıf yapar.
///
/// Kim, ne zaman çağırır?
///  - NotificationCreatedAsync : Persistence/Interceptors/NotificationPublishInterceptor
///                               (DB'ye yeni Notification kaydedilince otomatik; handler'lar ayrıca çağırmaz)
///  - OrderUpdatedAsync        : Features/Orders/Commands/UpdateOrderStatus (satıcı durumu değiştirince alıcıya)
///  - CartChangedAsync         : Features/Cart/CartService.ChangedAsync (her sepet değişikliğinde)
///                               ve CreateOrder (sipariş verilince sepet boşaldığı için)
///
/// IHubContext&lt;AppHub&gt;: hub'ın dışından (handler'lardan) bağlı istemcilere mesaj göndermeyi sağlar.
public class SignalRRealtimeNotifier(IHubContext<AppHub> hub, ILogger<SignalRRealtimeNotifier> logger) : IRealtimeNotifier
{
    public Task NotificationCreatedAsync(Guid userId, NotificationDto notification, CancellationToken ct = default) =>
        SendAsync(userId, RealtimeEvents.Notification, notification, ct);

    public Task OrderUpdatedAsync(Guid userId, string orderNo, string status, CancellationToken ct = default) =>
        SendAsync(userId, RealtimeEvents.OrderUpdated, new { orderNo, status }, ct);

    public Task CartChangedAsync(Guid userId, CartDto cart, CancellationToken ct = default) =>
        SendAsync(userId, RealtimeEvents.CartChanged, cart, ct);

    private async Task SendAsync(Guid userId, string method, object payload, CancellationToken ct)
    {
        try
        {
            // Clients.User(id): bu kullanıcının açık TÜM bağlantıları (web sekmeleri + mobil).
            // Kullanıcı o an bağlı değilse mesaj sessizce düşer (kuyruğa alınmaz); bildirim zaten DB'de
            // durduğu için kullanıcı sayfayı açtığında normal REST isteğiyle görür.
            await hub.Clients.User(userId.ToString()).SendAsync(method, payload, ct);
        }
        catch (Exception ex)
        {
            // anlık bildirim "en iyi çaba": asıl işlem (sipariş, sepet...) zaten kaydedildi
            // bu yüzden hata yukarı fırlatılmaz; aksi halde SignalR sorunu yüzünden sipariş isteği başarısız görünürdü
            logger.LogWarning(ex, "SignalR {Method} olayı {UserId} kullanıcısına gönderilemedi", method, userId);
        }
    }
}
