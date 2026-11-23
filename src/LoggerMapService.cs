using System;
using System.Collections.Generic;

namespace NLog.VictoriaLogs.BPMSoft
{
    internal sealed class LoggerMapService
    {
        private static readonly Lazy<LoggerMapService> _instance =
            new Lazy<LoggerMapService>(() => new LoggerMapService());

        public static LoggerMapService Instance => _instance.Value;

        private readonly IReadOnlyList<LoggerMappingRule> _rules;

        private LoggerMapService()
        {
            _rules = LoggerMappingBuilder.Build();
        }

        public string Resolve(LogEventInfo logEvent)
        {
            string loggerName = logEvent.LoggerName;

            if (string.IsNullOrWhiteSpace(loggerName))
            {
                return "Common.log";
            }

            foreach (var rule in _rules)
            {
                if (!rule.LoggingRule.NameMatches(loggerName))
                {
                    continue;
                }

                if (!rule.LoggingRule.IsLoggingEnabledForLevel(logEvent.Level))
                {
                    continue;
                }

                if (rule.FileName == ".log")
                {
                    rule.FileName = rule.LoggingRule.LoggerNamePattern + rule.FileName;
                }

                return rule.FileName;
            }

            return ResolveFallback(logEvent);
        }

        private static string ResolveFallback(LogEventInfo logEvent)
        {
            if (logEvent.Level <= LogLevel.Debug)
            {
                return "Debug.log";
            }
            else if (logEvent.Level >= LogLevel.Error)
            {
                return "Error.log";
            }

            return "Common.log";
        }
    }
}
