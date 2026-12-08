using GKU.DigitaleLiturgie.BijbelRepository.Extensions;
using GKU.DigitaleLiturgie.LiedbundelsRepository.Extensions;
using GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation.Extensions;
using GKU.DigitaleLiturgie.WebApp.Services;
using GKU.PortaalApi.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddPageRoute("/Dienst", "/dienst/{id:int}");
    options.Conventions.AddPageRoute("/Dienst", "/{kerk}");
});
builder.Services.AddMemoryCache();
builder.Services.AddGkuPortaalApiClient();
builder.Services.AddBijbelRepository();
builder.Services.AddLiedbundelsRepository();
builder.Services.AddInterpreters();
builder.Services.AddScoped<BijbeltekstModelFactory>();
builder.Services.AddScoped<LiedtekstModelFactory>();
builder.Services.AddScoped<DienstModelFactory>();
builder.Services.AddScoped<DienstService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
