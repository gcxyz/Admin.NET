# 关闭占用 5005 端口的进程
pwsh -ExecutionPolicy Bypass -File scripts/kill-port.ps1 5005

# 启动后端服务
dotnet run --framework net8.0
