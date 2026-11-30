using TeamChat.Api.Errors;
using TeamChat.Api.Realtime;
using TeamChat.Contexts;
using TeamChat.Infrastructure;
using TeamChat.Shared.Json;

var builder = WebApplication.CreateBuilder(args);

// Composition root: the only place that knows every layer.
builder.Services.AddContexts();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.ConfigureHttpJsonOptions(options => TeamChatJson.Configure(options.SerializerOptions));
builder.Services
    .AddControllers()
    .AddJsonOptions(options => TeamChatJson.Configure(options.JsonSerializerOptions))
    // A body that can't be read (bad JSON, invalid UUID) gets the contract's error format, not ProblemDetails.
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = ErrorHandler.InvalidRequest;
        // Leave 4xx responses empty here so ErrorHandler.WriteEmptyErrorAsync fills them in the contract's format.
        options.SuppressMapClientErrors = true;
    });
builder.Services.AddExceptionHandler<ErrorHandler>();

var app = builder.Build();

await app.Services.MigrateDatabaseAsync();

// ErrorHandler (registered above) writes every error; the fallback below only runs if it ever declines.
app.UseExceptionHandler(new ExceptionHandlerOptions { ExceptionHandler = _ => Task.CompletedTask });
app.UseStatusCodePages(ErrorHandler.WriteEmptyErrorAsync);
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });

app.MapGet("/health", async (IServiceProvider services, CancellationToken ct) =>
    await services.CanReachDatabaseAsync(ct)
        ? Results.Ok(new { status = "UP", components = new { database = "UP" } })
        : Results.Json(new { status = "DOWN", components = new { database = "DOWN" } }, statusCode: StatusCodes.Status503ServiceUnavailable));

app.MapControllers();
app.MapWebSocketGateway();

app.Run();
