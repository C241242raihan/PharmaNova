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
            string currentUsernameKey,
            string currentRole,
            bool isAdmin,
            CancellationToken cancellationToken = default);

        Task<MedicineAutoFillResult> SuggestMedicineDetailsAsync(
            string medicineName,
            string? strength,
            IReadOnlyList<string> categories,
            IReadOnlyList<string> types,
            IReadOnlyList<string> units,
            CancellationToken cancellationToken = default);
    }
}