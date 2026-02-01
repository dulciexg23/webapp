# AudioTourApp

Ung dung mobile duoc viet bang `.NET MAUI 9` va hien tai chi target `Android`.

## Yeu cau

- `Visual Studio 2022` voi workload MAUI hoac `.NET SDK 9`
- `dotnet workload install maui`
- `Android SDK`
- Android emulator hoac thiet bi that

## Cai dat

Tu thu muc goc repo:

```powershell
dotnet restore mobile/AudioTourApp/AudioTourApp.csproj
$sdk = Join-Path $env:LOCALAPPDATA 'Android\\Sdk'
dotnet build mobile/AudioTourApp/AudioTourApp.csproj -f net9.0-android -p:AndroidSdkDirectory="$sdk"
```

## Cai APK vao emulator

```powershell
$adb = Join-Path $env:LOCALAPPDATA 'Android\\Sdk\\platform-tools\\adb.exe'
$apk = 'mobile/AudioTourApp/bin/Debug/net9.0-android/com.vinhkhanh.audiotour-Signed.apk'
& $adb install -r $apk
```

## Cau hinh API mac dinh

App dang mac dinh tro toi:

- `http://10.0.2.2:18080/api` tren Android emulator

Neu chay voi may that, vao trang `Settings` trong app va sua lai base URL theo IP may chu.

## Kiem tra nhanh

1. Chay API local truoc.
2. Mo app.
3. Vao `Settings` va bam kiem tra ket noi.
4. Thu dong bo du lieu, QR scan, va history.
