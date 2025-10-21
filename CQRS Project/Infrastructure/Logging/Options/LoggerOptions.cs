namespace Nodi.Shared.Infrastructure.Logging.Options;

public class LoggerOptions
{
    public const string Logger = nameof(Logger);
    public string Level { get; set; }
    public int ElapsedMsWarningThreshold { get; set; } = 1500;
    public ConsoleOptions Console { get; set; }
    public FileOptions File { get; set; }
    public SeqOptions Seq { get; set; }
    public IDictionary<string, string> Overrides { get; set; }
    public IEnumerable<string> ExcludePaths { get; set; }
    public IEnumerable<string> ExcludeProperties { get; set; }
    public IDictionary<string, object> Tags { get; set; }
}