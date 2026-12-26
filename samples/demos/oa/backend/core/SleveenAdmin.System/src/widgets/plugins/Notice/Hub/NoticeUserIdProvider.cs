using Microsoft.AspNetCore.SignalR;
using SleveenAdmin.Foundation.Auth;

namespace SleveenAdmin.System.Notice.Hubs;

public sealed class NoticeUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        CurrentUser.GetUserId(connection.User)?.ToString();
}
