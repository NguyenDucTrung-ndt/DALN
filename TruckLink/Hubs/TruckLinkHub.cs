using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace TruckLink.Hubs;

/// <summary>
/// Hub SignalR thời gian thực cho thông báo nhận chuyến, chuyến mới phù hợp và cập nhật trạng thái.
/// </summary>
[Authorize]
public class TruckLinkHub : Hub
{
}
