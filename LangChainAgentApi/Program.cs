using LangChainAgentApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title   = "LangChain Agent API",
        Version = "v1",
    });
});

builder.Services.AddScoped<IAgentService, LangChainAgentService>();
builder.Services.AddScoped<RagService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "LangChain Agent API v1");
    c.RoutePrefix = string.Empty;
});

app.UseCors();
app.MapControllers();

app.Run();