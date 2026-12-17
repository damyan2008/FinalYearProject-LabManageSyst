using Diplomna.Core.Services;

namespace Diplomna.API.BackgroundServices
{
    /// <summary>
    /// Once a minute, runs every autobuy setting whose time has come.
    /// Each setting runs in its own scope, so one failing setting doesn't stop the others.
    /// </summary>
    public class AutoBuyScheduler : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<AutoBuyScheduler> logger;

        public AutoBuyScheduler(IServiceScopeFactory scopeFactory, ILogger<AutoBuyScheduler> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            do
            {
                try
                {
                    await this.RunDueSettingsAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    // E.g. the database is unreachable or a migration hasn't been applied yet: try again next minute.
                    this.logger.LogError(ex, "Could not check for due autobuy settings.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }

        private async Task RunDueSettingsAsync(CancellationToken stoppingToken)
        {
            var now = DateTime.UtcNow;
            List<int> dueIds;

            using (var scope = this.scopeFactory.CreateScope())
            {
                dueIds = await scope.ServiceProvider.GetRequiredService<IAutoBuyService>()
                    .GetDueSettingIdsAsync(now, stoppingToken);
            }

            foreach (var settingId in dueIds)
            {
                stoppingToken.ThrowIfCancellationRequested();

                try
                {
                    using var scope = this.scopeFactory.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IAutoBuyService>().RunAsync(settingId, now, stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    this.logger.LogError(ex, "Autobuy setting {SettingId} failed to run; its next run was moved on.", settingId);

                    // A fresh scope: the failed one may hold half-made changes.
                    using var scope = this.scopeFactory.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<IAutoBuyService>().SkipRunAsync(settingId, now, stoppingToken);
                }
            }
        }
    }
}
