using NLog.Config;
using NLog.Targets;
using NLog.Targets.Wrappers;
using System.Collections.Generic;
using System.IO;

namespace NLog.VictoriaLogs.BPMSoft
{
    internal static class LoggerMappingBuilder
    {
        public static IReadOnlyList<LoggerMappingRule> Build()
        {
            var result = new List<LoggerMappingRule>();

            var config = LogManager.Configuration;

            if (config == null)
            {
                return result;
            }

            foreach (var loggingRule in config.LoggingRules)
            {
                if (IsCatchAllRule(loggingRule))
                {
                    continue;
                }

                foreach (var target in loggingRule.Targets)
                {
                    var fileTarget = UnwrapFileTarget(target);

                    if (fileTarget == null)
                    {
                        continue;
                    }

                    string fileName = GetFileName(fileTarget);

                    if (string.IsNullOrWhiteSpace(fileName))
                    {
                        continue;
                    }

                    result.Add(new LoggerMappingRule
                    {
                        LoggingRule = loggingRule,
                        FileName = fileName
                    });
                }
            }

            return result;
        }

        private static bool IsCatchAllRule(LoggingRule rule)
        {
            var pattern = rule.LoggerNamePattern?.Trim();

            return string.IsNullOrWhiteSpace(pattern) || pattern == "*";
        }

        private static FileTarget UnwrapFileTarget(Target target)
        {
            switch (target)
            {
                case FileTarget fileTarget:
                    return fileTarget;

                case WrapperTargetBase wrapper:
                    return UnwrapFileTarget(wrapper.WrappedTarget);

                default:
                    return null;
            }
        }

        private static string GetFileName(FileTarget fileTarget)
        {
            try
            {
                string path = fileTarget.FileName.Render(
                    LogEventInfo.CreateNullEvent());

                return Path.GetFileName(path);
            }
            catch
            {
                return null;
            }
        }
    }
}
