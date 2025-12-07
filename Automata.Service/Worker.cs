namespace Automata.Service
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly Orchestrator _orchestrator;

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
            _orchestrator = new Orchestrator();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Automata Service running.");
            _orchestrator.Start(stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
