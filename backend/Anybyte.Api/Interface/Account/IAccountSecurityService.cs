using Anybyte.Contracts;
using Anybyte.Models;
namespace Anybyte.Interface;
public interface IAccountSecurityService
{
    bool Enabled { get; }
    bool RequireGitHubCode { get; }
    Task<EmailFlowResponse> StartLoginAsync(User user);
    Task<EmailFlowResponse> StartRegistrationAsync(User user, string? passwordHash = null, string? name = null);
    Task<EmailFlowResponse> PendingAsync();
    Task<EmailFlowResponse> EnrolEmailAsync(ChangeEmailRequest request);
    Task<EmailFlowResponse> ChangePasswordAsync(ChangePasswordRequest request);
    Task<EmailFlowResponse> ChangeEmailAsync(ChangeEmailRequest request);
    Task<EmailFlowResponse> ResendAsync();
    Task<object> ConfirmAsync(EmailCodeRequest request);
    Task CancelAsync();
    Task RequestRecoveryAsync(PasswordRecoveryRequest request);
    Task VerifyRecoveryAsync(EmailCodeRequest request);
    Task CompleteRecoveryAsync(RecoveredPasswordRequest request);
}
