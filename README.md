<div align="center">

# MagicOnline Asset Studio

**Bộ công cụ tùy biến hình ảnh, khung sao, trang bị, nhạc nền & tra cứu rớt ải cho MagicOnline**  
**All-in-one visual skin editor, audio customizer, APK exporter & stage drop lookup for MagicOnline**

[![Download Latest](https://img.shields.io/badge/⬇️_Tải_Bản_Mới_Nhất-v0.12.17-2563eb?style=for-the-badge)](https://github.com/Du0ngVanBa0/MagicOnline-AssetStudio/releases/latest)
[![MagicDB Web](https://img.shields.io/badge/🌐_Web_Tra_Cứu_Ải-MagicDB-c084fc?style=for-the-badge)](https://du0ngvanba0.github.io/MagicDB/)

</div>

---

## Tải đúng file · Choose your download

**Cài lần đầu trên Windows: tải [MagicOnline-SkinKit-v0.12.17.zip](https://github.com/Du0ngVanBa0/MagicOnline-AssetStudio/releases/download/v0.12.17/MagicOnline-SkinKit-v0.12.17.zip) — bộ đầy đủ, khoảng 188 MB.**

| File trong Assets | Dùng khi nào? |
|---|---|
| **`MagicOnline-SkinKit-v0.12.17.zip`** | **Cài lần đầu.** Có Studio, tài nguyên gốc `apk_decompiled` và `tools`. Chỉ cần tải file này để bắt đầu. |
| `MagicOnline-Patch-v0.12.17.zip` | Gói cập nhật cho người đã có bộ SkinKit. Ưu tiên chức năng cập nhật trong Studio để giữ các chỉnh sửa đang có. |
| `MagicOnline-AssetStudio.exe` | File chương trình lẻ; cần bộ tài nguyên và công cụ trong thư mục SkinKit hiện có. Không phải bộ cài đầy đủ. |
| `Source code (zip)` / `Source code (tar.gz)` | Mã nguồn cho lập trình viên; không cần tải để sử dụng Studio. |

### Bắt đầu trên PC

1. Tải **SkinKit ZIP** ở trên hoặc mở **Assets** tại [release PC v0.12.17](https://github.com/Du0ngVanBa0/MagicOnline-AssetStudio/releases/tag/v0.12.17).
2. **Giải nén toàn bộ** vào một thư mục riêng. Mở `MagicOnline-AssetStudio.exe` trong thư mục đó, cùng với `apk_decompiled` và `tools`; không chạy trực tiếp bên trong ZIP.
3. Chỉnh skin trong Studio → **Xuất APK (Build + Sign)**. Cần Java khi xuất APK. File game đã xuất nằm trong thư mục `output`.

**Dùng Android?** Tải **[MagicOnline-ModStudio-Android-v1.0.10.apk](https://github.com/Du0ngVanBa0/MagicOnline-ModAndroid/releases/download/v1.0.10/MagicOnline-ModStudio-Android-v1.0.10.apk)** và cài trực tiếp trên điện thoại/giả lập.

### English quick start

**First Windows install: download the full `MagicOnline-SkinKit-v0.12.17.zip`.** Extract the entire ZIP, then run `MagicOnline-AssetStudio.exe` beside the included `apk_decompiled` and `tools` folders. Java is needed when exporting a game APK; exported APKs are saved in `output`.

The **Patch ZIP** is for existing SkinKit installations; use the in-app updater when possible. The standalone **EXE** needs the existing kit folders. **Source code** archives are for developers, not installers. Android users should download the **APK** linked above.

---

## 📸 Xem Trước Giao Diện · Screenshots

### 1. Chỉnh Sửa Ảnh Tướng, Khung Sao & Xem Trước 1:1 · Asset Editor & Live Preview
![Asset Editor](docs/screenshots/studio-assets.png)

### 2. Thông Tin Tướng Chi Tiết (Skill · Awake · Kích Duyên) · Full In-Game Hero Info
![Hero Info](docs/screenshots/studio-hero-info.png)

### 3. Tra Cứu Rớt Ải Tích Hợp Sẵn · Built-in Stage Drop Lookup
![Stage Drop Lookup](docs/screenshots/studio-lookup.png)

### 4. Studio Nhạc Nền & Âm Thanh · BGM Playlist & Audio Studio
![Audio Studio](docs/screenshots/studio-audio.png)

---

## 🇻🇳 Tiếng Việt

### ✨ Tính năng nổi bật
- **Tùy biến hình ảnh toàn diện (3.800+ mục):** Thay đổi ảnh tướng (Toàn thân & Avatar đội hình), khung sao `1★–8★`, trang bị, đạo cụ, hình nền và các thành phần giao diện game.
- **Xem trước trực tiếp 1:1:** Hiển thị đúng bố cục thẻ tướng và avatar đội hình như trong game ngay khi bạn kéo, phóng to/thu nhỏ hoặc cắt ảnh.
- **Chỉnh ảnh nhanh gọn:** Hỗ trợ cắt 4 cạnh mượt mà, cắt phần tràn đáy thẻ, tự cắt Avatar từ ảnh toàn thân và xóa nền đen trong 1 bấm.
- **Nhạc nền & Âm thanh:** Hỗ trợ lặp 1 bài nhạc nền xuyên suốt cả khi vào trận, tạo playlist phát tuần tự hoặc xáo trộn ngẫu nhiên, kích âm lượng và thay từng âm thanh hiệu ứng.
- **Xem Thông Tin Tướng Chi Tiết (Skill · Awake · Kích Duyên):** Xem đầy đủ chỉ số cơ bản & tăng trưởng, kỹ năng Nộ/Nội tại/Đánh thường, 10 mốc Thức tỉnh (Awake) và 6 Kích duyên tướng/trang bị của toàn bộ tướng ngay trong tab Tài Nguyên kèm nút sao chép nhanh.
- **Tra Cứu Rớt Ải tích hợp sẵn:** Tìm nhanh mọi mảnh tướng, tướng nguyên con, trang bị và nguyên liệu trên toàn bộ **2.358 ải** (`Normal`, `Hard / Elite`, `Nightmare SSS`), xem đầy đủ chi tiết từng ải và sao chép danh sách gửi bạn bè.
- **Hỗ trợ song ngữ (`VI ⇄ EN`):** Chuyển đổi trực tiếp giữa Tiếng Việt và English ngay trên thanh tiêu đề.
- **Đóng gói APK 1 bấm & Cập nhật an toàn:** Tự đóng gói, ký APK ra thẳng `output\MagicOnline-CustomSkin-Signed_YYYYMMDD_HHMMSS.apk` (tự dọn file tạm `unsigned`) và tự cập nhật an toàn mà vẫn giữ nguyên 100% skin & nhạc bạn đã tạo.

### 📦 Hướng dẫn sử dụng
1. Tải bản mới nhất tại trang **[Releases](https://github.com/Du0ngVanBa0/MagicOnline-AssetStudio/releases/latest)**.
2. Tải gói **`MagicOnline-SkinKit-v0.12.17.zip`** (đã bao gồm đầy đủ `MagicOnline-AssetStudio.exe`, bộ tài nguyên gốc `apk_decompiled` và `tools`), giải nén rồi mở **`MagicOnline-AssetStudio.exe`** *(dùng ngay không cần cài đặt thêm, chỉ cần có Java khi Xuất APK)*.
3. Chỉnh sửa ảnh/nhạc theo ý muốn → bấm **Xuất APK (Build + Sign)** ở góc trên bên phải.

---

## 🇬🇧 English

### ✨ Key Features
- **Full Visual Customization (3,800+ assets):** Customize hero illustrations (Full Body & Squad Avatars), `1★–8★` frames, equipment, props, backgrounds, and UI graphics.
- **1:1 Live In-Game Preview:** Preview exact in-game card & squad avatar layering in real time while panning, zooming, or cropping.
- **Fast Built-in Image Editor:** Smooth 4-edge cropping, bottom card-plaque clipping, one-click Avatar cropping from full-body art, and black background removal.
- **BGM & Sound Effects Studio:** Loop a single track seamlessly through battles, build sequential or shuffled playlists, boost volume, and replace individual sound effects.
- **Full In-Game Hero Info (Skills · Awaken · Fate Bonds):** Inspect base stats & growth, Ultimate/Talent/Normal skills, all 10 Awaken passive milestones, and all 6 Hero/Equipment Fate bonds directly inside the Assets tab with one-click copy.
- **Built-in Stage Drop Lookup:** Search hero fragments, hero cards, equipment, and materials across all **2,358 campaign stages** (`Normal`, `Hard / Elite`, `Nightmare SSS`) with full stage breakdowns and one-click copy.
- **Bilingual UI (`EN ⇄ VI`):** Switch between English and Vietnamese instantly from the header bar.
- **One-Click APK Export & Safe Updates:** Exports timestamped signed APKs directly to `output\MagicOnline-CustomSkin-Signed_YYYYMMDD_HHMMSS.apk` (auto-cleaning unsigned temp files) and upgrades safely without losing any of your custom skins or audio.

### 📦 Getting Started
1. Download the latest release from **[Releases](https://github.com/Du0ngVanBa0/MagicOnline-AssetStudio/releases/latest)**.
2. Download **`MagicOnline-SkinKit-v0.12.17.zip`** (includes `MagicOnline-AssetStudio.exe`, clean original `apk_decompiled` assets, and `tools`), extract it, and launch **`MagicOnline-AssetStudio.exe`** *(ready to run immediately; Java is only needed when exporting APKs)*.
3. Customize your visuals/audio and click **Export APK (Build + Sign)** in the top-right corner.

---

<div align="center">
  <sub>from <b>Du0ngVanBa0</b> with love ♥ · <a href="https://github.com/Du0ngVanBa0">github.com/Du0ngVanBa0</a></sub>
</div>
