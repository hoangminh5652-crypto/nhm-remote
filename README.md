# NHM Remote

App dieu khien may tinh Windows tu xa qua trinh duyet (dien thoai hoac PC khac), kieu nhu UltraViewer/TeamViewer nhung don gian, mien phi, mo o che do am (system tray) va **tu dong khoi dong lai neu bi dong**.

> App nay chi danh cho dieu khien may tinh (chuot, ban phim, man hinh, tac vu he thong). De choi game/stream game do hoa cao (PES2013, v.v.), hay tiep tuc dung **Moonlight + Sunshine** nhu truoc - NHM Remote khong thay the viec choi game.

## Tai ve

Vao tab **Releases** cua repo nay, tai file `NHM-Remote.exe` va `NHM-Remote-Service.exe`, dat 2 file nay trong cung 1 thu muc tren may tinh (vi du `C:\NHM Remote\`), roi chay `NHM-Remote.exe`.

## Lan dau chay

1. Chay `NHM-Remote.exe`. App se hien 1 hop thoai yeu cau **dat mat khau** (it nhat 6 ky tu) - day la mat khau de dang nhap tu dien thoai/trinh duyet, ban tu dat.
2. Sau khi dat mat khau, Windows se hien **1 hop thoai UAC** hoi quyen Admin - bam **Yes** de app tu cai dat "Dich vu bao ve" (Watchdog). Day la buoc duy nhat can lam, chi 1 lan.
3. App se thu nho xuong **icon nho o khay he thong (system tray)**, canh dong ho Windows. Nhap chuot phai vao icon de xem menu, nhap 2 lan de mo cua so chinh (co hien dia chi truy cap + ma QR).

## Dich vu bao ve (Watchdog) la gi?

Day la 1 **Windows Service** ten `NHM Remote Watchdog Service` - ban co the thay no trong Task Manager (tab Services), trong `services.msc`, va trong danh sach ung dung da cai - **khong an giau**. No chi lam 1 viec: neu `NHM-Remote.exe` bi dong (do ai do vo tinh bam tat, hoac Windows restart), dich vu nay se tu dong mo lai app sau khoang 12 giay, de ban khong bao gio bi "mat ket noi" vi ai do dong app ma khong biet.

Ban co the go dich vu nay bat ky luc nao tu menu khay he thong (chuot phai vao icon > Dich vu bao ve > Go dich vu bao ve).

**Luu y khi dung tren may tinh cong ty:** hay xin phep bo phan IT truoc khi cai bat ky phan mem dieu khien tu xa nao, bao gom app nay, tren thiet bi cua cong ty. App nay khong an giau ten hay hoat dong khoi Task Manager/danh sach dich vu.

## Truy cap tu dien thoai / trinh duyet

- NHM Remote chi mo cong qua **dia chi Tailscale** (100.x.x.x) va localhost - **khong mo ra Internet cong khai**, nen ban can cai [Tailscale](https://tailscale.com) tren ca may tinh va dien thoai, dang nhap cung 1 tai khoan.
- Mo cua so chinh cua NHM Remote tren may tinh, quet ma QR bang camera dien thoai (hoac go tay dia chi hien thi) de mo trong Safari/Chrome.
- Dang nhap bang mat khau da dat. Co the bam "Them vao man hinh chinh" (Add to Home Screen) tren Safari de co icon nhu app thiet.

## Tinh nang

- **Dashboard**: CPU, RAM, o dia, pin, nhiet do CPU (neu may ho tro), toc do mang, thoi gian hoat dong, dia chi Tailscale.
- **Dieu khien**: xem man hinh truc tiep (MJPEG), dieu khien chuot (cham/click/cuon), ban phim (go van ban + 1 so phim dac biet), gui Ctrl+Alt+Del, che do rieng tu (lam den man hinh thuc te, nguoi dieu khien van xem duoc).
- **Tac vu nhanh**: khoa man hinh, ngu, khoi dong lai, tat may, hen gio tat may, am luong, bat/tat tay cam gan san cua ROG Xbox Ally, chup man hinh, 2 chieu clipboard, mo ung dung/loi tat tuy chinh.
- **Nhat ky dang nhap**: 20 lan gan nhat (thanh cong/sai), kem dia chi IP.
- **An toan**: mat khau bam PBKDF2 (khong luu dang ro), phien dang nhap qua cookie, tu khoa IP sau 5 lan sai trong 15 phut, chi lang nghe tren mang Tailscale/local - khong mo port ra Internet.

## Han che da biet

1. Khong the xem/dieu khien man hinh khi Windows dang o **man hinh khoa** (lock screen) - chi dung duoc khi da dang nhap Windows. Day la han che cua ky thuat chup man hinh dung trong app.
2. App nay **khong toi uu cho choi game** (do tre cao hon stream game chuyen dung). Hay dung Moonlight + Sunshine cho PES2013 hoac game khac.

## Build tu ma nguon

```
dotnet publish src/NhmRemote/NhmRemote.csproj -c Release -r win-x64 --self-contained true -o publish/app
dotnet publish src/NhmRemote.Watchdog/NhmRemote.Watchdog.csproj -c Release -r win-x64 --self-contained true -o publish/watchdog
```

GitHub Actions (`.github/workflows/build.yml`) tu dong build tren moi lan push len `main`, va tao Release khi push tag dang `v*` (vi du `v1.0.0`).
