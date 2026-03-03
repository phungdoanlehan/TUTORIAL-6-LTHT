using LAB6_TUTORIAL_LTHT; 

IHost host = Host.CreateDefaultBuilder(args)
    .UseWindowsService(options =>
    {
        // Tên này sẽ hiển thị trong danh sách Services của Windows
        options.ServiceName = "Trading Background Service";
    })
    .ConfigureServices(services =>
    {
        // Đăng ký class Worker để chạy ngầm
        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync();