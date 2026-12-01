using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SmartCanteen.API.Configuration;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Models;

namespace SmartCanteen.API.Services;

public sealed class MockPaymentProvider : IPaymentProvider
{
    private readonly byte[] _hmacKey;

    public MockPaymentProvider(IOptions<JwtOptions> jwtOptions)
    {
        _hmacKey = SHA256.HashData(
            Encoding.UTF8.GetBytes($"SmartCanteen.MockPaymentGateway.v1:{jwtOptions.Value.SigningKey}"));
    }

    public string ProviderName => "MockGateway";

    public GatewayOrderResult CreateGatewayOrder(Guid paymentId, decimal amount)
    {
        var providerOrderId = $"mock_ord_{Guid.NewGuid():N}"[..24];
        return new GatewayOrderResult(
            ProviderName,
            providerOrderId,
            Sign(paymentId, providerOrderId, amount, PaymentStatuses.Paid),
            Sign(paymentId, providerOrderId, amount, PaymentStatuses.Failed));
    }

    public bool VerifySignature(
        Guid paymentId,
        string providerOrderId,
        decimal amount,
        string outcome,
        string signature)
    {
        if (string.IsNullOrWhiteSpace(signature)) return false;
        var expected = Encoding.UTF8.GetBytes(Sign(paymentId, providerOrderId, amount, outcome));
        var actual = Encoding.UTF8.GetBytes(signature.Trim().ToLowerInvariant());
        return expected.Length == actual.Length && CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    public string CreateTransactionReference(Guid paymentId) =>
        $"mock_txn_{paymentId:N}"[..24];

    private string Sign(Guid paymentId, string providerOrderId, decimal amount, string outcome)
    {
        var canonical = $"{paymentId:D}|{providerOrderId}|{amount.ToString("F2", CultureInfo.InvariantCulture)}|{outcome}";
        var hash = HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
