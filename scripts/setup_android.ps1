dotnet workload install android

# install Microsoft OpenJDK 21 using winget if not already installed
if (-not (Get-Command java -ErrorAction SilentlyContinue)) {
    Write-Host "Microsoft OpenJDK 21 is not installed. Installing..."
    winget install Microsoft.OpenJDK.21
} else {
    Write-Host "Microsoft OpenJDK 21 is already installed."
}
$java_path = (Get-Command java).Source.Replace("bin\java.exe", "")
[Environment]::SetEnvironmentVariable("JAVA_HOME", $java_path, "User")

# Create directories for Android SDK if they don't exist
$cmdline_present = $false
Write-Host "Creating Android SDK directories..."
if (-not (Test-Path -Path "C:\Workspace\tools\android-sdk")) {
    mkdir C:\Workspace\tools\android-sdk
}
if (-not (Test-Path -Path "C:\Workspace\tools\android-sdk\cmdline-tools")) {
    mkdir C:\Workspace\tools\android-sdk\cmdline-tools
}
if (-not (Test-Path -Path "C:\Workspace\tools\android-sdk\cmdline-tools\latest")) {
    mkdir C:\Workspace\tools\android-sdk\cmdline-tools\latest
}
else {
    $cmdline_present = $true
}
if (-not (Test-Path -Path "C:\Workspace\tools\android-sdk\platform-tools")) {
    mkdir C:\Workspace\tools\android-sdk\platform-tools
}
if (-not (Test-Path -Path "C:\Workspace\tools\android-sdk\emulator")) {
    mkdir C:\Workspace\tools\android-sdk\emulator
}

if ($cmdline_present) {
    Write-Host "Android SDK Command-line Tools already present. Skipping download."
}
else {
    write-Host "Downloading and installing Android SDK Command-line Tools..."
    # Download and unzip the Android SDK Command-line Tools from https://dl.google.com/android/repository/commandlinetools-win_latest.zip into C:\Workspace\tools\android-sdk\cmdline-tools\latest
    Invoke-WebRequest -Uri https://dl.google.com/android/repository/commandlinetools-win_latest.zip -OutFile C:\Workspace\tools\android-sdk\cmdline-tools\latest.zip
    Expand-Archive -Path C:\Workspace\tools\android-sdk\cmdline-tools\latest.zip -DestinationPath C:\Workspace\tools\android-sdk\cmdline-tools\latest
    Move-Item -Path C:\Workspace\tools\android-sdk\cmdline-tools\latest\cmdline-tools\* -Destination C:\Workspace\tools\android-sdk\cmdline-tools\latest\
    Remove-Item -Path C:\Workspace\tools\android-sdk\cmdline-tools\latest.zip
    Remove-Item -Path C:\Workspace\tools\android-sdk\cmdline-tools\latest\cmdline-tools
}

# set environment variables for Android SDK if not already set
if (-not [Environment]::GetEnvironmentVariable("ANDROID_HOME", "User")) {
    Write-Host "Setting ANDROID_HOME environment variable..."
    [Environment]::SetEnvironmentVariable("ANDROID_HOME", "C:\Workspace\tools\android-sdk", "User")
}
if (-not [Environment]::GetEnvironmentVariable("ANDROID_SDK_ROOT", "User")) {
    Write-Host "Setting ANDROID_SDK_ROOT environment variable..."
    [Environment]::SetEnvironmentVariable("ANDROID_SDK_ROOT", "C:\Workspace\tools\android-sdk", "User")
}
if (-not [Environment]::GetEnvironmentVariable("PATH", "User").Contains("C:\Workspace\tools\android-sdk\cmdline-tools\latest\bin")) {
    Write-Host "Adding Android SDK tools to PATH environment variable..."
    [Environment]::SetEnvironmentVariable("PATH", "C:\Workspace\tools\android-sdk\cmdline-tools\latest\bin;C:\Workspace\tools\android-sdk\platform-tools;C:\Workspace\tools\android-sdk\emulator;$env:PATH", "User")
}

write-Host "Installing Android SDK components..."
sdkmanager "build-tools;36.1.0" "platforms;android-36" "platform-tools" "emulator" "system-images;android-36;google_apis;x86_64"

write-Host "Creating Android Virtual Device (AVD)..."
avdmanager create avd -n MonPixel -k "system-images;android-36;google_apis;x86_64" -d "pixel_7"
