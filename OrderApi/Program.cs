using OrderApi.Orders;

namespace OrderApi;

public static class Program
{
    public static void Main(string[] args)
    {
        CreateApplication(args).Run();
    }

    public static WebApplication CreateApplication(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(Program).Assembly.GetName().Name
        });

        builder.Services.AddControllers()
            .ConfigureApiBehaviorOptions(options => options.SuppressMapClientErrors = true);
        builder.Services.AddSingleton<OrderRepository>();
        builder.Services.AddSingleton<OrderService>();

        var app = builder.Build();
        app.MapControllers();
        return app;
    }
}
