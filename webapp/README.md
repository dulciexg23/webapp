# Vinh Khanh Audio Tour

Workspace nay gom 3 phan chinh:

- `mobile/AudioTourApp`: app Android .NET MAUI.
- `artifacts/aspnet-api`: backend ASP.NET Core + MySQL.
- `artifacts/web-cms`: web CMS React + Vite.

## Chuan bi truoc khi zip gui nguoi khac

De giam dung luong ma khong xoa nham source, chay tu thu muc goc:

```powershell
corepack pnpm run share:preview
corepack pnpm run share:clean
```

Script `share:clean` chi xoa cac file sinh ra khi build/chay local:

- `node_modules`
- `bin`, `obj`, `dist`, `coverage`
- SQLite tam va log o `artifacts/`

Script khong xoa source code, lockfile, file SQL seed, hay tai nguyen trong `mobile/AudioTourApp/Resources`.

Neu script bao con file dang bi khoa, dong app hoac process dang su dung file do roi chay lai `corepack pnpm run share:clean`.

## Yeu cau cai dat

Neu nguoi nhan can chay day du toan bo he thong, may Windows nen co:

- `Node.js` 20+
- `pnpm` (co the dung `corepack enable`)
- `.NET SDK 9`
- `.NET MAUI workload`
- `Android SDK`
- `MySQL` hoac `XAMPP`

Kiem tra nhanh:

```powershell
node -v
corepack pnpm -v
dotnet --version
adb version
```

## Cai dependencies

Tai root repo:

```powershell
corepack enable
pnpm install
```

## Database local

API mac dinh dung MySQL tai:

- host: `127.0.0.1`
- port: `3306`
- database: `vinh_khanh_tour`
- user: `root`
- password: rong

File seed can giu lai:

- [exports/database_mysql.sql](/d:/Code-Cleaner-Tool/exports/database_mysql.sql)

Co 2 cach import:

1. Dung phpMyAdmin trong XAMPP, tao database `vinh_khanh_tour`, sau do import file `exports/database_mysql.sql`.
2. Hoac dung `mysql.exe` va import bang lenh phu hop voi may cua ban.

API cung doc duoc bien moi truong sau neu muon doi cau hinh:

- `MYSQL_CONNECTION_STRING`
- `MYSQL_HOST`
- `MYSQL_PORT`
- `MYSQL_DATABASE`
- `MYSQL_USER`
- `MYSQL_PASSWORD`

## Chay backend API

```powershell
dotnet restore artifacts/aspnet-api/VinhKhanhApi.csproj
dotnet run --project artifacts/aspnet-api/VinhKhanhApi.csproj
```

Mac dinh API lang nghe tai:

- `http://127.0.0.1:18080`
- health check: `http://127.0.0.1:18080/api/health`

Neu muon doi cong, dat bien moi truong `PORT` truoc khi chay.

## Chay web CMS

```powershell
corepack pnpm --dir artifacts/web-cms dev
```

Mac dinh web CMS chay tai:

- `http://127.0.0.1:5173`

Web proxy API toi:

- `http://127.0.0.1:18080`

Neu can doi cong hoac doi backend:

```powershell
$env:PORT='15173'
$env:API_ORIGIN='http://127.0.0.1:18080'
corepack pnpm --dir artifacts/web-cms dev
```

## Chay mobile app Android

```powershell
dotnet workload install maui
dotnet restore mobile/AudioTourApp/AudioTourApp.csproj
$sdk = Join-Path $env:LOCALAPPDATA 'Android\\Sdk'
dotnet build mobile/AudioTourApp/AudioTourApp.csproj -f net9.0-android -p:AndroidSdkDirectory="$sdk"
```

App Android mac dinh goi API:

- `http://10.0.2.2:18080/api` tren emulator

Neu can cai APK len emulator:

```powershell
$adb = Join-Path $env:LOCALAPPDATA 'Android\\Sdk\\platform-tools\\adb.exe'
$apk = 'mobile/AudioTourApp/bin/Debug/net9.0-android/com.vinhkhanh.audiotour-Signed.apk'
& $adb install -r $apk
```

## Kiem tra nhanh sau khi cai

1. API tra ve `status: ok` tai `/api/health`.
2. Web CMS mo duoc tren `http://127.0.0.1:5173`.
3. App Android mo duoc va neu dung emulator thi de URL API la `http://10.0.2.2:18080/api`.

## Ghi chu khi chia se

- Khong can gui `node_modules`, `bin`, `obj`, `dist`.
- Nen giu `pnpm-lock.yaml` de nguoi nhan cai dung version.
- Nen giu `exports/database_mysql.sql` de nguoi nhan co du lieu mau.
- `mobile/README.md` co huong dan rieng cho phan mobile.
