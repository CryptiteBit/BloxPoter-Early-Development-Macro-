param([switch]$Elevated)

Add-Type -AssemblyName PresentationFramework
Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase

$root = Split-Path -Parent $PSScriptRoot
$appDir = Join-Path $root "app"
$exePath = Join-Path $appDir "BloxPoter.exe"
$csproj = Join-Path $root "src\BloxPoter.csproj"
$logPath = Join-Path $PSScriptRoot "build.log"
$wizardLogPath = Join-Path $PSScriptRoot "wizard.log"
$logoPath = Join-Path $root "src\Assets\logo.png"
$buildMarkerPath = Join-Path $appDir "build-version.txt"

function Get-SourceVersion {
    $versionFile = Join-Path $root "src\Models\VersionHistory.cs"
    if (-not (Test-Path $versionFile)) { return $null }
    $content = Get-Content $versionFile -Raw
    $match = [regex]::Match($content, 'CurrentVersion\s*=\s*"([^"]+)"')
    if ($match.Success) { return $match.Groups[1].Value }
    return $null
}

function Write-WizardLog {
    param([string]$Message)
    try {
        $line = "[{0:yyyy-MM-dd HH:mm:ss}] {1}" -f (Get-Date), $Message
        Add-Content -Path $wizardLogPath -Value $line -ErrorAction SilentlyContinue
    } catch { }
}

Write-WizardLog "Wizard starting. Elevated=$Elevated"

function Test-IsAdmin {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p = New-Object Security.Principal.WindowsPrincipal($id)
    return $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

if (-not (Test-IsAdmin) -and -not $Elevated) {
    try {
        Write-WizardLog "Requesting elevation..."
        Start-Process -FilePath "powershell.exe" `
            -ArgumentList "-WindowStyle Hidden -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Elevated" `
            -Verb RunAs -ErrorAction Stop
        exit
    } catch {
        Write-WizardLog "Elevation declined or failed: $($_.Exception.Message)"
    }
}

[xml]$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="BloxPoter Setup" Height="420" Width="520"
        WindowStyle="None" ResizeMode="NoResize"
        WindowStartupLocation="CenterScreen"
        Background="#0E0E0E" ShowInTaskbar="True">

    <Window.Resources>
        <Style x:Key="WizardButton" TargetType="Button">
            <Setter Property="Foreground" Value="#EDEDED"/>
            <Setter Property="FontFamily" Value="Consolas"/>
            <Setter Property="FontWeight" Value="Bold"/>
            <Setter Property="FontSize" Value="12"/>
            <Setter Property="Padding" Value="16,8"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Background" Value="#1A1A1A"/>
            <Setter Property="BorderBrush" Value="#2E2E2E"/>
            <Setter Property="BorderThickness" Value="1"/>
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border x:Name="bd" Background="{TemplateBinding Background}"
                                BorderBrush="{TemplateBinding BorderBrush}"
                                BorderThickness="{TemplateBinding BorderThickness}">
                            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True">
                                <Setter TargetName="bd" Property="BorderBrush" Value="#C4202F"/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key="WizardPrimaryButton" TargetType="Button" BasedOn="{StaticResource WizardButton}">
            <Setter Property="Background" Value="#C4202F"/>
            <Setter Property="Foreground" Value="#0E0E0E"/>
            <Setter Property="BorderBrush" Value="#C4202F"/>
        </Style>

        <Style x:Key="CloseBtn" TargetType="Button">
            <Setter Property="Background" Value="Transparent"/>
            <Setter Property="Foreground" Value="#8A8A8A"/>
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="FontSize" Value="12"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border Background="{TemplateBinding Background}">
                            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                        </Border>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
            <Style.Triggers>
                <Trigger Property="IsMouseOver" Value="True">
                    <Setter Property="Background" Value="#C4202F"/>
                    <Setter Property="Foreground" Value="#0E0E0E"/>
                </Trigger>
            </Style.Triggers>
        </Style>

        <Style TargetType="ProgressBar">
            <Setter Property="Background" Value="#1A1A1A"/>
            <Setter Property="Foreground" Value="#C4202F"/>
            <Setter Property="BorderThickness" Value="0"/>
            <Setter Property="Height" Value="4"/>
        </Style>
    </Window.Resources>

    <Border BorderBrush="#242424" BorderThickness="1">
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="30"/>
                <RowDefinition Height="*"/>
                <RowDefinition Height="Auto"/>
                <RowDefinition Height="86"/>
            </Grid.RowDefinitions>

            <Grid Grid.Row="0" Background="#161616" Name="HeaderBar">
                <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Margin="12,0,0,0">
                    <Image Name="HeaderLogo" Width="14" Height="14" Margin="0,0,8,0"/>
                    <TextBlock Text="BloxPoter Setup" Foreground="#8A8A8A" FontFamily="Consolas" FontSize="11"/>
                    <TextBlock Name="AdminBadgeText" Text="" Foreground="#39C48A" FontFamily="Consolas" FontSize="9"
                               FontWeight="Bold" Margin="10,0,0,0" VerticalAlignment="Center"/>
                </StackPanel>
                <Button Name="CloseButton" Content="X" Style="{StaticResource CloseBtn}"
                        HorizontalAlignment="Right" Width="30" Height="30"/>
            </Grid>

            <StackPanel Grid.Row="1" VerticalAlignment="Center" HorizontalAlignment="Left" Margin="34,10,34,0">
                <StackPanel Orientation="Horizontal" Margin="0,0,0,16">
                    <Image Name="MainLogo" Width="36" Height="36" Margin="0,0,12,0"/>
                    <TextBlock Name="TitleText" Text="Checking your setup..." Foreground="#C4202F"
                               FontFamily="Consolas" FontSize="16" FontWeight="Bold" VerticalAlignment="Center"/>
                </StackPanel>
                <ScrollViewer MaxHeight="90" HorizontalScrollBarVisibility="Disabled" VerticalScrollBarVisibility="Auto">
                    <TextBlock Name="DetailText" Text="" Foreground="#9A9A9A" FontFamily="Consolas" FontSize="11"
                               TextWrapping="Wrap" MaxWidth="452"/>
                </ScrollViewer>
            </StackPanel>

            <Border Grid.Row="2" Name="TroubleshootPanel" Background="#161010" BorderBrush="#3A1F22" BorderThickness="1"
                    Margin="34,8,34,0" Padding="12" Visibility="Collapsed">
                <StackPanel>
                    <TextBlock Name="TroubleshootTitle" Text="likely cause" Foreground="#C4202F"
                               FontFamily="Consolas" FontSize="10" FontWeight="Bold" Margin="0,0,0,5"/>
                    <TextBlock Name="TroubleshootText" Foreground="#9A9A9A" FontFamily="Consolas" FontSize="10"
                               TextWrapping="Wrap"/>
                </StackPanel>
            </Border>

            <StackPanel Grid.Row="3" VerticalAlignment="Center" Margin="34,8,34,14">
                <StackPanel Name="ButtonRow" Orientation="Horizontal" Margin="0,0,0,10">
                    <Button Name="ActionButton" Content="Download .NET SDK" Visibility="Collapsed"
                            Style="{StaticResource WizardPrimaryButton}" Margin="0,0,8,0"/>
                    <Button Name="SecurityButton" Content="Open Windows Security" Visibility="Collapsed"
                            Style="{StaticResource WizardPrimaryButton}" Margin="0,0,8,0"/>
                    <Button Name="RetryButton" Content="Retry" Visibility="Collapsed"
                            Style="{StaticResource WizardButton}" Margin="0,0,8,0"/>
                    <Button Name="LogButton" Content="View Log" Visibility="Collapsed"
                            Style="{StaticResource WizardButton}"/>
                </StackPanel>
                <TextBlock Name="StatusText" Text="starting..." Foreground="#7A7A7A" FontFamily="Consolas"
                           FontSize="10" Margin="0,0,0,6" TextTrimming="CharacterEllipsis"/>
                <ProgressBar Name="ProgressBarCtl" IsIndeterminate="False" Value="0"/>
            </StackPanel>
        </Grid>
    </Border>
</Window>
"@

$reader = New-Object System.Xml.XmlNodeReader $xaml
$window = [Windows.Markup.XamlReader]::Load($reader)

$titleText = $window.FindName("TitleText")
$detailText = $window.FindName("DetailText")
$statusText = $window.FindName("StatusText")
$progressBar = $window.FindName("ProgressBarCtl")
$actionButton = $window.FindName("ActionButton")
$securityButton = $window.FindName("SecurityButton")
$retryButton = $window.FindName("RetryButton")
$logButton = $window.FindName("LogButton")
$closeButton = $window.FindName("CloseButton")
$headerBar = $window.FindName("HeaderBar")
$mainLogo = $window.FindName("MainLogo")
$headerLogo = $window.FindName("HeaderLogo")
$adminBadgeText = $window.FindName("AdminBadgeText")
$troubleshootPanel = $window.FindName("TroubleshootPanel")
$troubleshootTitle = $window.FindName("TroubleshootTitle")
$troubleshootText = $window.FindName("TroubleshootText")

if (Test-Path $logoPath) {
    try {
        $bitmap = New-Object System.Windows.Media.Imaging.BitmapImage
        $bitmap.BeginInit()
        $bitmap.UriSource = New-Object System.Uri($logoPath)
        $bitmap.CacheOption = "OnLoad"
        $bitmap.EndInit()
        $mainLogo.Source = $bitmap
        $headerLogo.Source = $bitmap
    } catch { }
}

if (Test-IsAdmin) { $adminBadgeText.Text = "admin" }

$closeButton.Add_Click({ $window.Close() })
$headerBar.Add_MouseLeftButtonDown({ $window.DragMove() })

function Set-Status {
    param([string]$Status)
    $statusText.Text = $Status
}

function Reset-Buttons {
    $actionButton.Visibility = "Collapsed"
    $securityButton.Visibility = "Collapsed"
    $retryButton.Visibility = "Collapsed"
    $logButton.Visibility = "Collapsed"
    $troubleshootPanel.Visibility = "Collapsed"
    $progressBar.IsIndeterminate = $false
    $progressBar.Value = 0
}

function Show-Failure {
    param([string]$Message, [string]$Cause = "likely cause")
    $progressBar.IsIndeterminate = $false
    $progressBar.Value = 0
    Set-Status "failed"
    $titleText.Text = "Build failed"
    if ([string]::IsNullOrWhiteSpace($Message)) {
        $Message = "No error text was captured. Click 'View Log' to inspect build.log manually."
    }
    $detailText.Text = $Message.Trim()
    $retryButton.Visibility = "Visible"
    $logButton.Visibility = "Visible"
    Write-WizardLog "FAILURE: $Message"

    $troubleshootTitle.Text = $Cause
    if ($Cause -ne "likely cause") {
        $troubleshootPanel.Visibility = "Visible"
    }
}

function Show-Diagnosis {
    param([string]$FullOutput)

    if ($FullOutput -match "(?i)access.*denied|denied.*access|unauthorizedaccess") {
        $troubleshootText.Text = "Windows Defender's Controlled Folder Access often blocks apps from writing to Desktop/Documents. Click 'Open Windows Security' -> Virus & threat protection -> Manage ransomware protection -> Controlled folder access, and allow this app, or turn it off. Moving this folder outside Desktop also works."
        $securityButton.Visibility = "Visible"
        return "Access denied by Windows"
    }
    if ($FullOutput -match "(?i)NETSDK1045|does not support targeting") {
        $troubleshootText.Text = "Your installed .NET SDK is older than what this project needs. Install the latest .NET 8 SDK from the button above, then Retry."
        $actionButton.Visibility = "Visible"
        return ".NET SDK too old"
    }
    if ($FullOutput -match "(?i)NU1101|NU1301|unable to load the service index|no such host is known") {
        $troubleshootText.Text = "This looks like a network problem - NuGet couldn't be reached. Check your internet connection (or a firewall/VPN blocking nuget.org) and Retry."
        return "Network / NuGet unreachable"
    }
    if ($FullOutput -match "(?i)there is not enough space") {
        $troubleshootText.Text = "Your disk is out of space. Free up some space on this drive and Retry."
        return "Disk full"
    }
    if ($FullOutput -match "(?i)being used by another process|cannot access the file") {
        $troubleshootText.Text = "Another process is holding a file open - close BloxPoter if it's running, close any editors/antivirus scan on this folder, then Retry."
        return "File in use"
    }
    return "likely cause"
}

$securityButton.Add_Click({
    try { Start-Process "windowsdefender://" } catch {
        Start-Process "ms-settings:windowsdefender"
    }
})

$script:job = $null
$script:buildTimer = $null
$script:outputSoFar = New-Object System.Text.StringBuilder

function Start-Build {
    try {
        Reset-Buttons
        $titleText.Text = "Building BloxPoter"
        $detailText.Text = "First-time setup, usually well under a minute."
        Set-Status "clearing old files..."
        $progressBar.IsIndeterminate = $true
        Write-WizardLog "Starting build."

        try {
            Get-Process -Name "BloxPoter" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
            Start-Sleep -Milliseconds 400
        } catch { }

        if (Test-Path $appDir) {
            try {
                Remove-Item $appDir -Recurse -Force -ErrorAction Stop
            } catch {
                Show-Failure "Could not clear the old app folder: $($_.Exception.Message)" (Show-Diagnosis $_.Exception.Message)
                return
            }
        }

        try {
            New-Item -ItemType Directory -Path $appDir -Force -ErrorAction Stop | Out-Null
            $testFile = Join-Path $appDir "__write_test.tmp"
            Set-Content -Path $testFile -Value "ok" -ErrorAction Stop
            Remove-Item $testFile -Force -ErrorAction SilentlyContinue
        } catch {
            $cause = Show-Diagnosis $_.Exception.Message
            Show-Failure "Access to this folder was denied by Windows: $($_.Exception.Message)" $cause
            return
        }

        Set-Status "starting dotnet publish..."
        $script:outputSoFar = New-Object System.Text.StringBuilder

        $script:job = Start-Job -ScriptBlock {
            param($csprojPath, $outDir, $workDir)
            Set-Location $workDir
            & dotnet publish $csprojPath -c Release -r win-x64 --self-contained true -o $outDir 2>&1 |
                ForEach-Object { $_.ToString() }
        } -ArgumentList $csproj, $appDir, $root

        $script:buildTimer = New-Object System.Windows.Threading.DispatcherTimer
        $script:buildTimer.Interval = [TimeSpan]::FromMilliseconds(300)

        $script:buildTimer.Add_Tick({
            try {
                $state = $script:job.State

                if ($state -eq "Running" -or $state -eq "NotStarted") {
                    $newChunk = Receive-Job $script:job 2>&1 | Out-String
                    if (-not [string]::IsNullOrEmpty($newChunk)) {
                        [void]$script:outputSoFar.Append($newChunk)
                        $lines = @($newChunk -split "`n" | Where-Object { $_.Trim().Length -gt 0 })
                        if ($lines.Count -gt 0) {
                            Set-Status ($lines[-1].Trim())
                        }
                    }
                } else {
                    $script:buildTimer.Stop()

                    $finalChunk = Receive-Job $script:job 2>&1 | Out-String
                    if (-not [string]::IsNullOrEmpty($finalChunk)) {
                        [void]$script:outputSoFar.Append($finalChunk)
                    }
                    Remove-Job $script:job -Force -ErrorAction SilentlyContinue

                    $fullOutput = $script:outputSoFar.ToString()
                    Set-Content -Path $logPath -Value $fullOutput -ErrorAction SilentlyContinue
                    Write-WizardLog "Build job ended in state $state."

                    if ($state -eq "Completed" -and (Test-Path $exePath)) {
                        $sourceVersion = Get-SourceVersion
                        if ($sourceVersion) {
                            Set-Content -Path $buildMarkerPath -Value $sourceVersion -ErrorAction SilentlyContinue
                        }
                        $progressBar.IsIndeterminate = $false
                        $progressBar.Value = 100
                        Set-Status "build complete"
                        $titleText.Text = "All set"
                        $detailText.Text = "Launching BloxPoter..."
                        Write-WizardLog "Build succeeded (version $sourceVersion), launching."
                        Start-Sleep -Milliseconds 250
                        Start-Process $exePath
                        $window.Close()
                    } else {
                        $errorLines = @($fullOutput -split "`n" | Where-Object { $_ -match "(?i)error" })
                        $message = if ($errorLines.Count -gt 0) {
                            (@($errorLines | Select-Object -First 3)) -join "`n"
                        } elseif (-not [string]::IsNullOrWhiteSpace($fullOutput)) {
                            $tailLines = @($fullOutput -split "`n" | Where-Object { $_.Trim().Length -gt 0 })
                            (@($tailLines | Select-Object -Last 6)) -join "`n"
                        } else {
                            "Build job ended in state '$state' with no captured output."
                        }
                        $cause = Show-Diagnosis $fullOutput
                        Show-Failure $message $cause
                    }
                }
            } catch {
                $script:buildTimer.Stop()
                Write-WizardLog "Timer tick exception: $($_.Exception.Message)"
                Show-Failure "Installer error while checking build status: $($_.Exception.Message)"
            }
        })

        $script:buildTimer.Start()
    } catch {
        Write-WizardLog "Start-Build exception: $($_.Exception.Message)"
        Show-Failure "Could not start the build: $($_.Exception.Message)"
    }
}

$retryButton.Add_Click({ Start-Build })
$logButton.Add_Click({
    if (Test-Path $logPath) { Start-Process notepad.exe $logPath }
    else { Show-Failure "No log file was created yet." }
})

$window.Add_Loaded({
    try {
        Set-Status "checking folders..."

        $missingFolders = @()
        foreach ($folder in @("src", "src\Assets", "src\Models", "src\Services")) {
            $p = Join-Path $root $folder
            if (-not (Test-Path $p)) { $missingFolders += $folder }
        }

        if ($missingFolders.Count -gt 0) {
            $titleText.Text = "Missing files detected"
            $detailText.Text = "These folders are missing: " + ($missingFolders -join ", ") + ". Please re-download BloxPoter."
            Set-Status "cannot continue"
            return
        }

        Set-Status "checking .NET SDK..."
        $dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue

        if (-not $dotnetCmd) {
            $titleText.Text = ".NET SDK required"
            $detailText.Text = "BloxPoter needs the .NET 8 SDK to build itself, once. Install it, then hit Retry."
            Set-Status "waiting for .NET install"
            $actionButton.Visibility = "Visible"
            $retryButton.Visibility = "Visible"
            $actionButton.Add_Click({
                Start-Process "https://dotnet.microsoft.com/download/dotnet/8.0"
            })
            return
        }

        if (Test-Path $exePath) {
            $sourceVersion = Get-SourceVersion
            $builtVersion = if (Test-Path $buildMarkerPath) { (Get-Content $buildMarkerPath -Raw).Trim() } else { $null }

            $isStale = ($null -eq $builtVersion) -or ($sourceVersion -and ($sourceVersion -ne $builtVersion))

            if (-not $isStale) {
                $progressBar.Value = 100
                Set-Status "ready ($builtVersion)"
                $titleText.Text = "All set"
                $detailText.Text = "Launching BloxPoter..."
                Start-Sleep -Milliseconds 150
                Start-Process $exePath
                $window.Close()
                return
            } else {
                Write-WizardLog "Version marker mismatch (source=$sourceVersion, built=$builtVersion), rebuilding."
            }
        }

        Start-Build
    } catch {
        Write-WizardLog "Window Loaded exception: $($_.Exception.Message)"
        Show-Failure "Unexpected installer error: $($_.Exception.Message)"
    }
})

try {
    $window.ShowDialog() | Out-Null
} catch {
    Write-WizardLog "Fatal ShowDialog exception: $($_.Exception.Message)"
}
