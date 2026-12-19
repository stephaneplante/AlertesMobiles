
emulator -avd MonPixel -no-snapshot-load &

dotnet build .\clients\AlertesMobiles.Client.Android -t:run -f net10.0-android