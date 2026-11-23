using NLog.Config;

namespace NLog.VictoriaLogs.BPMSoft
{
    internal sealed class LoggerMappingRule
    {
        public LoggingRule LoggingRule { get; set; }

        public string FileName { get; set; }
    }
}
