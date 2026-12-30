var builder = DistributedApplication.CreateBuilder(args);
var webScheme = Environment.GetEnvironmentVariable("APPHOST_WEB_SCHEME") ?? "https";
const int webPort = 5000;
var webOrigin = $"{webScheme}://localhost:{webPort}";
var isWebHttps = string.Equals(webScheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

var postgresPassword = builder.AddParameter("postgres-password");

var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithImageTag("17.12")
    .WithDataVolume(Environment.GetEnvironmentVariable("ENGLISH_SPRINT_POSTGRES_VOLUME")
        ?? "english-sprint-postgres-data")
    .WithPgAdmin(pgAdmin => pgAdmin.WithUrlForEndpoint("http", url => url.DisplayText = "pgAdmin"))
    .WithEndpoint(port: 5432, targetPort: 5432);

var applicationDatabase = postgres.AddDatabase("app");

var seeder = builder.AddProject<Projects.EnglishSprint_DataSeeder>("seeder")
    .WithReference(applicationDatabase)
    .WithEnvironment("ENGLISH_SPRINT_SEED", "true")
    .WaitFor(postgres);

#pragma warning disable ASPIRECERTIFICATES001 // WithHttpsDeveloperCertificate
var api = builder.AddProject<Projects.EnglishSprint_Api>("api", launchProfileName: "https")
    .WithReference(applicationDatabase)
    .WaitFor(postgres)
    .WaitForCompletion(seeder)
    .WithEnvironment("Cors__AllowedOrigins__0", webOrigin)
    .WithHttpsDeveloperCertificate()
    .WithExternalHttpEndpoints()
    .WithUrl("/scalar", "Scalar")
    .WithUrls(context =>
    {
        for (var index = context.Urls.Count - 1; index >= 0; index--)
        {
            if (string.Equals(context.Urls[index].Endpoint?.EndpointName, "http", StringComparison.OrdinalIgnoreCase))
            {
                context.Urls.RemoveAt(index);
            }
        }
    });
#pragma warning restore ASPIRECERTIFICATES001

var web = builder.AddViteApp("web", "../../web")
    .WithYarn(installArgs: ["--frozen-lockfile"])
    .WithReference(api)
    .WaitFor(api)
    .WithEndpoint("http", endpoint =>
    {
        endpoint.Port = webPort;
        endpoint.TargetPort = webPort;
        endpoint.UriScheme = webScheme;
        endpoint.IsProxied = false;
    })
    .WithExternalHttpEndpoints()
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("https"))
    .WithUrls(context =>
    {
        foreach (var url in context.Urls)
        {
            url.DisplayText = "Frontend";
        }
    });

if (isWebHttps)
{
#pragma warning disable ASPIRECERTIFICATES001 // WithHttpsDeveloperCertificate
    web.WithHttpsDeveloperCertificate();
#pragma warning restore ASPIRECERTIFICATES001
}

builder.Build().Run();
