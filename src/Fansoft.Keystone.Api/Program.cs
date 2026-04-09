using Fansoft.Keystone.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSetupApi();
var app = builder.Build();
app.Run();
