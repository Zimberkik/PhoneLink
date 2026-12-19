$ErrorActionPreference = 'SilentlyContinue'
$dir    = 'C:\Users\NAVI\Documents\scrcpy-win64-v5.0.1'
$adb    = Join-Path $dir 'adb.exe'
$ipFile = Join-Path $dir 'phone-ip.txt'
$port   = 5555

function Show-Box($msg) {
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.MessageBox]::Show($msg, 'Телефон — подключение', 'OK', 'Warning') | Out-Null
}

function Get-Devices {
    (& $adb devices) | Select-Object -Skip 1 |
        Where-Object { $_ -match '\sdevice$' } |
        ForEach-Object { ($_ -split '\s+')[0] }
}

# already mirroring? do nothing
$running = $false
try { if (Get-Process -Name scrcpy -ErrorAction Stop) { $running = $true } } catch { }
if ($running) { exit 0 }

& $adb start-server | Out-Null

$ip = ''
if (Test-Path $ipFile) { $ip = (Get-Content $ipFile -Raw).Trim() }

$serial = ''

# 1) last known IP over Wi-Fi
if ($ip) {
    & $adb connect "${ip}:${port}" | Out-Null
    Start-Sleep -Milliseconds 1200
    if (Get-Devices | Where-Object { $_ -eq "${ip}:${port}" }) { $serial = "${ip}:${port}" }
}

# 2) fallback: cable plugged in -> switch phone to Wi-Fi and remember new IP
if (-not $serial) {
    $usb = Get-Devices | Where-Object { $_ -notlike '*:*' } | Select-Object -First 1
    if ($usb) {
        & $adb -s $usb tcpip $port | Out-Null
        Start-Sleep -Seconds 2
        $line = (& $adb -s $usb shell "ip -f inet addr show wlan0" 2>$null) | Select-String 'inet '
        if ("$line" -match 'inet (\d+\.\d+\.\d+\.\d+)') {
            $ip = $matches[1]
            Set-Content -Path $ipFile -Value $ip -Encoding ASCII
            & $adb connect "${ip}:${port}" | Out-Null
            Start-Sleep -Seconds 1
            if (Get-Devices | Where-Object { $_ -eq "${ip}:${port}" }) { $serial = "${ip}:${port}" }
        }
    }
}

if (-not $serial) {
    Show-Box "Телефон не найден по Wi-Fi.`n`nЧто делать:`n1) Проверь, что телефон и ПК в одной Wi-Fi сети.`n2) Или подключи телефон кабелем и запусти ярлык снова — он сам переключит телефон в режим Wi-Fi и запомнит новый IP.`n`nДанные на телефоне не пострадают."
    exit 1
}

# --- win32 helpers to hide ONLY scrcpy's own console window ---
Add-Type -Namespace Win32 -Name Win -MemberDefinition @'
[return: MarshalAs(UnmanagedType.Bool)]
public delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
[DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc lpEnumFunc, IntPtr lParam);
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);
[DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
'@

$proc = Start-Process -FilePath (Join-Path $dir 'scrcpy.exe') -WorkingDirectory $dir -PassThru -ArgumentList @(
    "--serial=$serial",
    '--max-size=1280',
    '--video-bit-rate=12M',
    '--max-fps=60',
    '--stay-awake',
    '--window-title=Phone-WiFi',
    '--keyboard=uhid',
    '--mouse=uhid'
)

if (-not $proc) { exit 1 }

$script:hiddenCount = 0
$cb = [Win32.Win+EnumProc]{
    param($h, $l)
    $ownerPid = [uint32]0
    [void][Win32.Win]::GetWindowThreadProcessId($h, [ref]$ownerPid)
    if ($ownerPid -eq $proc.Id) {
        $sb = New-Object System.Text.StringBuilder 256
        [void][Win32.Win]::GetClassName($h, $sb, 256)
        if ($sb.ToString() -eq 'ConsoleWindowClass') {
            [void][Win32.Win]::ShowWindow($h, 0)   # 0 = hide the console, 6 = minimize
            $script:hiddenCount++
        }
    }
    return $true
}

# poll every 10 ms for up to 5 s: catch the console the moment it is created
$sw = [System.Diagnostics.Stopwatch]::StartNew()
while ($sw.ElapsedMilliseconds -lt 5000) {
    [void][Win32.Win]::EnumWindows($cb, [IntPtr]::Zero)
    if ($script:hiddenCount -gt 0) { break }
    Start-Sleep -Milliseconds 10
}

# safety pass in case the console window is re-created later
Start-Sleep -Milliseconds 400
[void][Win32.Win]::EnumWindows($cb, [IntPtr]::Zero)
