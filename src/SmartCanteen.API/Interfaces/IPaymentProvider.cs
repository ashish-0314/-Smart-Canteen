namespace SmartCanteen.API.Interfaces;

public sealed record GatewayOrderResult(
    string ProviderName,
    string ProviderOrderId,
    string ApproveSignature,
    string FailSignature);

public interface IPaymentProvider
{
    string ProviderName { get; }
    GatewayOrderResult CreateGatewayOrder(Guid paymentId, decimal amount);
    bool VerifySignature(Guid paymentId, string providerOrderId, decimal amount, string outcome, string signature);
    string CreateTransactionReference(Guid paymentId);
}
