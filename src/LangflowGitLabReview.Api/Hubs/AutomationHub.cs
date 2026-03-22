using Microsoft.AspNetCore.SignalR;

namespace LangflowGitLabReview.Api.Hubs;

public sealed class AutomationHub : Hub
{
    // The Next.js frontend will connect here to listen for server-pushed events.
    // We don't necessarily need any client-to-server methods yet, but the class is required 
    // to type the IHubContext injection.
}
