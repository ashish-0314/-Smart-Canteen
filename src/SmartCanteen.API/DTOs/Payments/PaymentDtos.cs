using System.ComponentModel.DataAnnotations;

namespace SmartCanteen.API.DTOs.Payments;

public sealed class CreatePaymentRequest
{
    [Required]
    public Guid OrderId { get; init; }
}

public sealed class VerifyPaymentRequest
{
    [Required]
    public Guid PaymentId { get; init; }

    [Required, StringLength(100)]
    public required string ProviderOrderId { get; init; }

    [Required, StringLength(20)]
    public required string Outcome { get; init; }

    [Required, StringLength(256)]
    public required string Signature { get; init; }
}

public sealed record PaymentResponse(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string PaymentMethod,
    string PaymentStatus,
    string Provider,
    string? ProviderOrderId,
    string? TransactionReference,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record PaymentIntentResponse(
    PaymentResponse Payment,
    string Currency,
    string MockApproveSignature,
    string MockFailSignature);
