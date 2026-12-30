using EnglishSprint.Api;
using EnglishSprint.Api.Endpoints;
using EnglishSprint.Application;
using EnglishSprint.Infrastructure;
using EnglishSprint.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddApiServices(builder.Environment);

var app = builder.Build();

await app.ApplyMigrationsAsync();

app.MapDefaultEndpoints();
app.UseApiPipeline(app.Environment);

app.MapOpenApi();

if (app.Environment.IsDevelopment())
{
    app.MapScalarApiReference();
}

if (!app.Environment.IsStaging())
{
    app.UseHttpsRedirection();
}
app.MapEndpoints(EnglishSprint.Api.AssemblyReference.Assembly);

app.Run();

public partial class Program;
