using ImageRecognitionApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Increase upload limit to 20 MB
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = 20 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(k =>
    k.Limits.MaxRequestBodySize = 20 * 1024 * 1024);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddScoped<IImageRecognitionService, ImageRecognitionService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
