param(
    [int]$port
)

# 查找占用指定端口的进程
$processes = netstat -ano | findstr ":$port"

if ($processes) {
    Write-Host "端口 $port 被占用，正在关闭占用该端口的进程..."
    
    # 提取进程 ID
    $pids = $processes | ForEach-Object {
        $parts = $_ -split '\s+'
        $parts[-1]
    }
    
    # 去重
    $uniquePids = $pids | Select-Object -Unique
    
    # 终止进程
    foreach ($pid in $uniquePids) {
        try {
            Stop-Process -Id $pid -Force
            Write-Host "已关闭进程 ID: $pid"
        } catch {
            Write-Host "关闭进程 ID: $pid 失败: $_"
        }
    }
} else {
    Write-Host "端口 $port 未被占用"
}
