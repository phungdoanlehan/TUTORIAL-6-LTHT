using Microsoft.Win32;
using System.Runtime.Versioning;

namespace LAB6_TUTORIAL_LTHT;

[SupportedOSPlatform("windows")]
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private string _inputFolder = "";
    private string _processedFolder = "";
    private int _intervalSeconds = 30;

    // Câu 3: Khai báo biến để giám sát file và Semaphore để xử lý đa luồng an toàn
    private FileSystemWatcher? _watcher;
    private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(5);

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    // Câu 2: Đọc cấu hình từ Windows Registry
    private void LoadRegistrySettings()
    {
        try
        {
            using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"Software\TradingService"))
            {
                if (key == null)
                {
                    // Task 2.2: Xử lý trường hợp Key không tồn tại
                    _logger.LogError("Registry Key 'HKLM\\Software\\TradingService'khong ton tai !");
                    _inputFolder = @"C:\Trading\Input";
                    _processedFolder = @"C:\Trading\Processed";
                }
                else
                {
                    // Task 2.1: Đọc các giá trị String và DWORD
                    _inputFolder = key.GetValue("InputFolder")?.ToString() ?? "";
                    _processedFolder = key.GetValue("ProcessedFolder")?.ToString() ?? "";
                    _intervalSeconds = Convert.ToInt32(key.GetValue("IntervalSeconds") ?? 30);
                }
            }
        }
        catch (Exception ex)
        {
            // Task 2.3: Log lỗi nếu cấu hình không hợp lệ
            _logger.LogCritical($"Loi cau hinh Registry: {ex.Message}");
        }
    }

    // Câu 1: Log khi Service Start
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("--- Trading Service STARTING at: {time} ---", DateTimeOffset.Now);
        LoadRegistrySettings();

        // Tạo thư mục nếu chưa có để tránh lỗi
        if (!Directory.Exists(_inputFolder)) Directory.CreateDirectory(_inputFolder);
        if (!Directory.Exists(_processedFolder)) Directory.CreateDirectory(_processedFolder);

        return base.StartAsync(cancellationToken);
    }

    // Câu 1 & 3: Vòng lặp thực thi và Giám sát file
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Câu 3: Khởi tạo FileSystemWatcher để bắt sự kiện file JSON mới (Task 3.1)
        _watcher = new FileSystemWatcher(_inputFolder, "*.json");
        _watcher.Created += async (s, e) => await ProcessFileAsync(e.FullPath);
        _watcher.EnableRaisingEvents = true;

        _logger.LogInformation("Dang giam sat thu muc: {path}", _inputFolder);

        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Service dang chay ... Kiem tra dinh ki moi  {s} giay.", _intervalSeconds);

            // Câu 1 Task 3: Background loop sử dụng Periodic execution
            await Task.Delay(_intervalSeconds * 1000, stoppingToken);
        }
    }

    // Câu 3: Xử lý file đồng thời (Concurrent Processing)
    private async Task ProcessFileAsync(string filePath)
    {
        // Task 3.2 & 3.4: Đảm bảo an toàn luồng (Thread safety) bằng Semaphore
        await _semaphore.WaitAsync();
        try
        {
            // Task 3.3: Chống xử lý trùng (Double processing)
            if (!File.Exists(filePath)) return;

            _logger.LogInformation($"Phat hien file moi : {Path.GetFileName(filePath)}");

            // Task 3.1: Đọc nội dung file
            string content = await File.ReadAllTextAsync(filePath);

            // Task 3.2: Giả lập xử lý (Simulate processing)
            await Task.Delay(2000);

            // Task 3.3: Di chuyển vào thư mục Processed
            string fileName = Path.GetFileName(filePath);
            string destPath = Path.Combine(_processedFolder, fileName);

            if (File.Exists(destPath)) File.Delete(destPath);
            File.Move(filePath, destPath);

            _logger.LogInformation($"Da xu ly xong va di chuyen : {fileName}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Loi khi xu li file  {filePath}: {ex.Message}");
        }
        finally
        {
            _semaphore.Release(); // Giải phóng luồng
        }
    }

    // Câu 1: Log khi Service Stop
    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("--- Trading Service STOPPED at: {time} ---", DateTimeOffset.Now);
        _watcher?.Dispose();
        return base.StopAsync(cancellationToken);
    }
}