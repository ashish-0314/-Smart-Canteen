namespace SmartCanteen.API.Configuration;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public string QrTokenPepper { get; set; } = string.Empty;

    public int TableSessionMinutes { get; set; } = 120;
}
