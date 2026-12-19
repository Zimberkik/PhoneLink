param(
    [ValidateSet('usb','wifi','auto')]
    [string]$Mode = 'auto'
)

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

function Get-UsbSerial {
    Get-Devices | Where-Object { $_ -notlike '*:*' } | Select-Object -First 1
}

function Get-WifiSerial {
    $ip = ''
    if (Test-Path $ipFile) { $ip = (Get-Content $ipFile -Raw).Trim() }
    if (-not $ip) { return '' }
    $want = "${ip}:${port}"
    if (-not (Get-Devices | Where-Object { $_ -eq $want })) {
        & $adb connect $want | Out-Null
        Start-Sleep -Milliseconds 1200
    }
    if (Get-Devices | Where-Object { $_ -eq $want }) { return $want }
    return ''
}

function Get-RunningSerial {
    $p = Get-Process -Name scrcpy -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $p) { return '' }
    $cmd = (Get-CimInstance Win32_Process -Filter "ProcessId=$($p.Id)").CommandLine
    if ($cmd -match '--serial=([^\s"]+)') { return $matches[1] }
    return '?'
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

function Start-Mirror($serial, $title) {
    $proc = Start-Process -FilePath (Join-Path $dir 'scrcpy.exe') -WorkingDirectory $dir -PassThru -ArgumentList @(
        "--serial=$serial",
        '--max-size=1280',
        '--video-bit-rate=12M',
        '--max-fps=60',
        '--stay-awake',
        "--window-title=$title",
        '--keyboard=uhid',
        '--mouse=uhid'
    )
    if (-not $proc) { return $null }

    $script:hiddenCount = 0
    $cb = [Win32.Win+EnumProc]{
        param($h, $l)
        $ownerPid = [uint32]0
        [void][Win32.Win]::GetWindowThreadProcessId($h, [ref]$ownerPid)
        if ($ownerPid -eq $proc.Id) {
            $sb = New-Object System.Text.StringBuilder 256
            [void][Win32.Win]::GetClassName($h, $sb, 256)
            if ($sb.ToString() -eq 'ConsoleWindowClass') {
                [void][Win32.Win]::ShowWindow($h, 0)   # 0 = hide the console
                $script:hiddenCount++
            }
        }
        return $true
    }

    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    while ($sw.ElapsedMilliseconds -lt 5000) {
        [void][Win32.Win]::EnumWindows($cb, [IntPtr]::Zero)
        if ($script:hiddenCount -gt 0) { break }
        Start-Sleep -Milliseconds 10
    }
    Start-Sleep -Milliseconds 400
    [void][Win32.Win]::EnumWindows($cb, [IntPtr]::Zero)

    return $proc
}

function Stop-Mirror {
    $p = Get-Process -Name scrcpy -ErrorAction SilentlyContinue
    if ($p) {
        $p | Stop-Process -Force
        Start-Sleep -Milliseconds 900
    }
}

# ---------------------------------------------------------------- main
& $adb start-server | Out-Null

$usb  = Get-UsbSerial
$wifi = ''

switch ($Mode) {
    'usb' {
        $serial = $usb
        if (-not $serial) {
            Show-Box "Кабель не найден.`n`nПроверь:`n1) Телефон подключён кабелем к ПК.`n2) На телефоне включена «Отладка по USB».`n3) На телефоне подтверждено окно «Разрешить отладку по USB».`n`nЕсли провод выдернут — запусти ярлык «Телефон (Wi-Fi)»."
            exit 1
        }
        $title = 'Phone-USB'
    }
    'wifi' {
        $wifi = Get-WifiSerial
        $serial = $wifi
        if (-not $serial) {
            $hint = ''
            if ($usb) {
                $hint = "`n`nКабель подключён — запусти ярлык «Телефон (USB)», он работает сразу."
            }
            Show-Box "Телефон не найден по Wi-Fi.`n`nЧто делать:`n1) Проверь, что телефон и ПК в одной Wi-Fi сети.`n2) Если телефон перезагружался — Wi-Fi отладка сбросилась: подключи кабель и запусти этот ярлык ещё раз, он поднимет её сам.$hint"
            exit 1
        }
        $title = 'Phone-WiFi'
    }
    default {
        if ($usb) {
            $serial = $usb
            $title  = 'Phone-USB'
        } else {
            $wifi   = Get-WifiSerial
            $serial = $wifi
            $title  = 'Phone-WiFi'
        }
        if (-not $serial) {
            Show-Box "Телефон не найден ни по USB, ни по Wi-Fi.`n`nПодключи кабель (и включи «Отладку по USB») или проверь Wi-Fi сеть."
            exit 1
        }
    }
}

# already mirroring the same device? do nothing
$running = Get-RunningSerial
if ($running -eq $serial) { exit 0 }

# switching device/mode: close the old mirror first
if ($running) { Stop-Mirror }

$proc = Start-Mirror $serial $title
if (-not $proc) { exit 1 }

# Auto mode only: if the active link drops, switch to the other one.
if ($Mode -eq 'auto') {
    $miss = 0
    while ($proc -and -not $proc.HasExited) {
        Start-Sleep -Seconds 3
        $devs = Get-Devices
        if ($devs -contains $serial) { $miss = 0; continue }

        $miss++
        if ($miss -lt 2) { continue }

        $new = Get-UsbSerial
        if (-not $new) { $new = Get-WifiSerial }
        if (-not $new -or $new -eq $serial) { $miss = 0; continue }

        Stop-Mirror
        $serial = $new
        if ($serial -like '*:*') { $title = 'Phone-WiFi' } else { $title = 'Phone-USB' }
        $proc = Start-Mirror $serial $title
        $miss = 0
    }
}
