var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();

app.Run();

// Exposed so integration tests can reference the entry point via WebApplicationFactory.
public partial class Program;
