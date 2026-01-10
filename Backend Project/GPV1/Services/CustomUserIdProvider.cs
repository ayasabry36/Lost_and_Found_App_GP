using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

public class CustomUserIdProvider : IUserIdProvider
{
    public string GetUserId(HubConnectionContext connection)
    {
        // This picks the unique user identifier from the JWT token
        return connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }
}
