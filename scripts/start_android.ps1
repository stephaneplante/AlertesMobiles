
emulator -avd MonPixel -no-snapshot-load &

dotnet build .\clients\android -t:run -f net10.0-android