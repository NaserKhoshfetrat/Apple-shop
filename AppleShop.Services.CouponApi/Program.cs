using AppleShop.Services.CouponApi.Utils;

var builder = WebApplication.CreateBuilder(args);

var _ProjectName = builder.Configuration.GetValue<string>("ProjectName", defaultValue: "AppleShop.Services.CouponApi");
Console.Title = _ProjectName;


builder.Logging.AddConsole();
builder.Logging.AddDebug();

#region Add services to the container.

builder.ConfigureServices();

builder.Services.AddControllers();

#endregion Add services to the container.

var app = builder.Build();

app.SetupMiddlewares();

debugHelper(app);

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

static void debugHelper(IApplicationBuilder app)
{
    app.Use(async (ctx, next) =>
    {
        Console.WriteLine($"[REQ] {ctx.Request.Method} {ctx.Request.Path}");
        await next();
        Console.WriteLine($"[RES] {ctx.Response.StatusCode}");
    });
    app.Use(async (context, next) =>
    {
        var authHeader = context.Request.Headers["Authorization"].ToString();
        Console.WriteLine($"Authorization header: {authHeader ?? "null"}");
        await next();
    });
}