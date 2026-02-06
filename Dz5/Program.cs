using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

Dictionary<string, double> courses = new()
{
    { "USD/EUR", 1.5 },
    { "EUR/USD", 0.5 },
    { "USD/UAH", 43 }
};

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

#region
//app.MapGet("/currencies", async context =>
//{
//    var currencies = courses.Keys;

//    context.Response.ContentType = "application/json";
//    await context.Response.WriteAsync(JsonSerializer.Serialize(currencies));
//});


//app.MapGet("/exchangeRate/{from}/{to}", async (HttpContext context, string from, string to) =>
//{
//    string key = $"{from}/{to}";

//    if (!courses.ContainsKey(key))
//    {
//        context.Response.StatusCode = 404;
//        await context.Response.WriteAsync(
//            JsonSerializer.Serialize(new { error = "No such currency pair" })
//        );
//        return;
//    }

//    context.Response.ContentType = "application/json";
//    await context.Response.WriteAsync(
//        JsonSerializer.Serialize(new
//        {
//            pair = key,
//            rate = courses[key]
//        })
//    );
//});


//app.MapGet("/convertCurrency/{from}/{to}/{amount}", async (HttpContext context, string from, string to, string amount) =>
//{
//    string key = $"{from}/{to}";

//    if (!courses.ContainsKey(key))
//    {
//        context.Response.StatusCode = 404;
//        await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "No such currency pair" }));
//        return;
//    }

//    if (!double.TryParse(amount, out var parsedAmount) || parsedAmount < 0)
//    {
//        context.Response.StatusCode = 400;
//        await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "Wrong amount" }));
//        return;
//    }

//    context.Response.ContentType = "application/json";
//    await context.Response.WriteAsync(JsonSerializer.Serialize(new
//        {
//            from,
//            to,
//            amount = parsedAmount,
//            result = parsedAmount * courses[key],
//            rate = courses[key]
//        }));
//});
#endregion

#region
//app.MapWhen(
//    context => context.Request.Path.StartsWithSegments("/pages"),
//    pagesApp =>
//    {
//        pagesApp.Run(async (context) =>
//        {
//            context.Response.ContentType = "text/html; charset=utf-8";

//            var path = context.Request.Path.Value!.ToLower();

//            switch (path)
//            {
//                case "/pages/home":
//                    await context.Response.WriteAsync("""
//                        <html>
//                        <body>
//                            <h1>Home</h1>
//                            <p>Welcome to our site</p>
//                        </body>
//                        </html>
//                    """);
//                    break;

//                case "/pages/about":
//                    await context.Response.WriteAsync("""
//                        <html>
//                        <body>
//                            <h1>About</h1>
//                            <p>About our company</p>
//                        </body>
//                        </html>
//                    """);
//                    break;

//                case "/pages/services":
//                    await context.Response.WriteAsync("""
//                        <html>
//                        <body>
//                            <h1>Services</h1>
//                            <p>Our services list</p>
//                        </body>
//                        </html>
//                    """);
//                    break;

//                case "/pages/contacts":
//                    await context.Response.WriteAsync("""
//                        <html>
//                        <body>
//                            <h1>Contacts</h1>
//                            <p>Contact us</p>
//                        </body>
//                        </html>
//                    """);
//                    break;

//                case "/pages/help":
//                    await context.Response.WriteAsync("""
//                        <html>
//                        <body>
//                            <h1>Help</h1>
//                            <p>Help page</p>
//                        </body>
//                        </html>
//                    """);
//                    break;

//                default:
//                    context.Response.StatusCode = 404;
//                    await context.Response.WriteAsync("""
//                        <html>
//                        <body>
//                            <h1>404</h1>
//                            <p>Page not found</p>
//                        </body>
//                        </html>
//                    """);
//                    break;
//            }
//        });
//    });

//app.Run(async (context) =>
//{
//    context.Response.StatusCode = 404;
//    context.Response.ContentType = "text/html; charset=utf-8";

//    await context.Response.WriteAsync("""
//        <html>
//        <body>
//            <h1>404</h1>
//            <p>Page not found</p>
//        </body>
//        </html>
//    """);
//});
#endregion

#region
//app.Use(async (context, next) =>
//{
//    var sw = Stopwatch.StartNew();
//    await next();
//    sw.Stop();

//    Console.WriteLine($"{context.Request.Method} {context.Request.Path} {sw.ElapsedMilliseconds}ms");
//});

//app.Use(async (context, next) =>
//{
//    const long maxSize = 1 * 1024 * 1024;

//    if (context.Request.ContentLength.HasValue && context.Request.ContentLength.Value > maxSize)
//    {
//        context.Response.StatusCode = 413;
//        await context.Response.WriteAsync("Payload Too Large");
//        return;
//    }

//    await next();
//});

//app.Run(async context =>
//{
//    long size = context.Request.ContentLength ?? 0;
//    await context.Response.WriteAsync($"sucsess {size} byte");
//});
#endregion

#region
var requests = new ConcurrentDictionary<string, int>();
var blocked = new ConcurrentDictionary<string, DateTime>();

string[] adminIps = { "127.0.0.1" };
const int limit = 2;
var blockTime = TimeSpan.FromMinutes(5);

app.Use(async (context, next) =>
{
    var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    if (blocked.TryGetValue(ip, out var until))
    {
        if (until > DateTime.UtcNow)
        {
            context.Response.StatusCode = 429;
            await context.Response.WriteAsync("Too many requests");
            return;
        }

        blocked.TryRemove(ip, out _);
        requests[ip] = 0;
    }

    var count = requests.AddOrUpdate(ip, 1, (_, v) => v + 1);

    if (count > limit)
    {
        blocked[ip] = DateTime.UtcNow.Add(blockTime);
        context.Response.StatusCode = 429;
        await context.Response.WriteAsync("IP blocked");
        return;
    }

    await next();
});

app.UseWhen(context => context.Request.Path.StartsWithSegments("/admin"), admin =>
{
    admin.Run(async context =>
    {
        var ip = context.Connection.RemoteIpAddress?.ToString();

        if (!adminIps.Contains(ip))
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsync("Access denied");
            return;
        }

        await context.Response.WriteAsync("Admin page");
    });
});

app.Run(async context =>
{
    await context.Response.WriteAsync("Welcome");
});

#endregion

app.Run();
