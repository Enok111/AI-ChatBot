$ErrorActionPreference = "SilentlyContinue"

Get-Process -Name "WhatsAppAIBusiness.Api" | Stop-Process -Force

Get-CimInstance Win32_Process |
    Where-Object {
        $_.Name -eq "dotnet.exe" -and
        $_.CommandLine -like "*WhatsAppAIBusiness.Api*" -and
        $_.CommandLine -like "*run*"
    } |
    ForEach-Object {
        Stop-Process -Id $_.ProcessId -Force
    }
