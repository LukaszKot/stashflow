using Stashflow.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddStashflowMessaging(builder.Configuration, _ => { });

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapOpenApi();

app.Run();
