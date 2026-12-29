using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AldinAldinAPI.SignalR.Hubs;

/// Tek hub: istemci yalnızca dinler, sunucu kullanıcıya özel olay gönderir (Clients.User = JWT NameIdentifier).
/// Olaylar: "notification", "orderUpdated", "cartChanged"  (bkz. RealtimeEvents)
///
/// Hub'ın içi bilinçli olarak boş:
///  - İstemcinin sunucuda çağıracağı bir metot yok (sepete ekleme vb. normal REST endpoint'leriyle yapılır).
///  - Olaylar hub'ın içinden değil, dışarıdan IHubContext&lt;AppHub&gt; ile gönderilir (bkz. SignalRRealtimeNotifier).
///  - [Authorize]: yalnızca geçerli JWT'si olan kullanıcı bağlanabilir; misafir bağlanamaz.
[Authorize]
public class AppHub : Hub;

/// İstemcilerin dinlediği olay adları. UI ve mobilde connection.on("notification", ...) ile aynı adlar kullanılır;
/// burada değiştirilen bir ad istemcide de değiştirilmelidir.
public static class RealtimeEvents
{
    /// Yeni bildirim kaydedildi. Veri: NotificationDto
    public const string Notification = "notification";
    /// Alıcının siparişinin durumu değişti. Veri: { orderNo, status }
    public const string OrderUpdated = "orderUpdated";
    /// Kullanıcının sepeti değişti. Veri: güncel CartDto (istemci sepeti yeniden çekmeden günceller)
    public const string CartChanged = "cartChanged";
}
