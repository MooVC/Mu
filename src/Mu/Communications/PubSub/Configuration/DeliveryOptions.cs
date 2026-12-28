namespace Mu.Communications.PubSub.Configuration;

using static Mu.Communications.PubSub.Configuration.DeliveryOptions_Resources;

/// <summary>
/// Controls reliable delivery. Register an instance in the Mu container to override the defaults.
/// </summary>
public sealed record DeliveryOptions
{
    /// <summary>Gets the maximum number of attempts for each subscription and event, including the first.</summary>
    /// <value>A positive count that includes the first attempt. The default is three.</value>
    public int MaxAttempts { get; init; } = 3;

    /// <summary>Gets the delay before an idle subscription checks for work again.</summary>
    /// <value>The interval between idle polls. The default is 250 milliseconds.</value>
    public TimeSpan PollInterval
    {
        get;
        init
        {
            if (value < TimeSpan.FromMilliseconds(1) || value > TimeSpan.FromMilliseconds(int.MaxValue))
            {
                throw new ArgumentOutOfRangeException(nameof(value), PollIntervalInvalid);
            }

            field = value;
        }
    } = TimeSpan.FromMilliseconds(250);

    /// <summary>Gets the minimum delay before a failed event can be attempted again.</summary>
    /// <value>The minimum time before a retry becomes eligible. The default is one second.</value>
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);
}