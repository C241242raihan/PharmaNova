using PharmaNova.ViewModels;

namespace PharmaNova.Services
{
    public interface IAiAssistantService
    {
        bool IsConfigured();
        Task<AiChatResponse> AskAsync(
            string userMessage,
            IReadOnlyList<AiChatTurn>? history,
            string currentUserName,
            string currentRole,
            CancellationToken cancellationToken = default);
    }
}