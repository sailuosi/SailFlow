using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace SleveenAdmin.System.Notice.Hubs;

[Authorize]
public sealed class MessageHub : Hub
{
}
