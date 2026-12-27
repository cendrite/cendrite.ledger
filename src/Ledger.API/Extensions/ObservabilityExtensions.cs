using System.Diagnostics.Metrics;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Ledger.API.Extensions;

public static class ObservabilityExtensions
{
    public static void AddObservability(this IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(r => r
                .AddService(
                    serviceName: "cendrite.ledger.svc",
                    serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString(),
                    serviceInstanceId: Environment.MachineName))
            .WithTracing(b => b
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddEntityFrameworkCoreInstrumentation()
                .AddNpgsql()
                .AddOtlpExporter())
            .WithMetrics(b => b
                .AddRuntimeInstrumentation()
                .AddNpgsqlInstrumentation()
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddView(TrimHistograms)
                .AddOtlpExporter());
    }

    public static void AddLogging(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();

        builder.Logging.AddOpenTelemetry(options =>
        {
            options.IncludeScopes = true;
            options.ParseStateValues = true;
            options.AddOtlpExporter();
        });

        builder.Logging.AddSimpleConsole(o =>
        {
            o.SingleLine = true;
            o.IncludeScopes = true;
            o.TimestampFormat = builder.Environment.IsDevelopment() ? "HH:mm:ss " : "yyyy-MM-ddTHH:mm:ss.fffZ ";
            o.UseUtcTimestamp = !builder.Environment.IsDevelopment();
        });
    }

    private static MetricStreamConfiguration? TrimHistograms(Instrument instrument) => instrument switch
    {
        { Name: "http.server.request.duration" or "http.client.request.duration" }
            => new ExplicitBucketHistogramConfiguration { Boundaries = [0.05, 0.25, 1, 5] },
        Histogram<double> or Histogram<long> or Histogram<int> => MetricStreamConfiguration.Drop,
        _ => null
    };
}
