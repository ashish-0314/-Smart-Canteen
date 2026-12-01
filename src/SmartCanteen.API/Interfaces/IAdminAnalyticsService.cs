using SmartCanteen.API.DTOs.Admin;

namespace SmartCanteen.API.Interfaces;

public interface IAdminAnalyticsService
{
    Task<AdminAnalyticsResponse> GetAnalyticsAsync(int days, CancellationToken cancellationToken);
}
