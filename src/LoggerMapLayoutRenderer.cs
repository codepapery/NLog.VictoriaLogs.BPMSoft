using NLog.LayoutRenderers;
using System.Text;

namespace NLog.VictoriaLogs.BPMSoft
{
    [LayoutRenderer("logger-map")]
    public sealed class LoggerMapLayoutRenderer : LayoutRenderer
    {
        protected override void Append(
            StringBuilder builder,
            LogEventInfo logEvent)
        {
            builder.Append(LoggerMapService.Instance.Resolve(logEvent));
        }
    }
}
