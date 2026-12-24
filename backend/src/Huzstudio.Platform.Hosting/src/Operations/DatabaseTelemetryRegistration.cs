using System.Data.Common;
namespace Huzstudio.Platform.Hosting;

public sealed record DatabaseTelemetryRegistration(Func<IServiceProvider, DbConnection> ResolveConnection);
