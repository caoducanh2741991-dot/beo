# BÉO Voice Studio Lite 4.1.5

Nhánh này chứa mã nguồn và quy trình tạo bản cập nhật cho Windows x64. Các tệp EXE ở thư mục gốc thuộc bản cũ. Không dùng chúng để mở bản 4.1.5.

## Cập nhật trên máy đang dùng

1. Lưu công việc và chờ hàng đợi dừng hẳn. Sao lưu thư mục ứng dụng và `%LOCALAPPDATA%\V15VoiceStudio` nếu cần quay về bản trước.
2. Từ **Thiết lập → Cập nhật từ ZIP**, chọn **BEO_Voice_Studio_Lite_4.1.5_Update.zip** nguyên gói. Nếu tải từ GitHub Actions, giải nén lớp ngoài BEO-Windows-415.zip đúng một lần để lấy gói này.
3. Chờ ứng dụng tự mở lại, kiểm tra số 4.1.5 trên thanh tiêu đề. Nghe thử một đoạn ngắn trước khi chạy cả hàng đợi.

Gói chỉ thay ứng dụng, trình cập nhật và mã nguồn liên quan. Giữ bộ giọng, runtime, dữ liệu cá nhân và cấu hình đã cài. Trình cập nhật đang chạy có thể vẫn ghi 4.1.2 trong lần nâng cấp đầu. Không chọn ZIP mã nguồn từ nút Code.

## Khi gặp sự cố

- Nếu đã thay EXE xong nhưng cửa sổ không hiện, mở PowerShell trong thư mục ứng dụng và chạy `.\V15VoiceStudio.exe --safe-mode`. Chế độ này dùng thư mục phiên tạm. Thoát và mở bình thường để dùng lại phiên cũ. Nhật ký lỗi khởi động nằm tại `%TEMP%\BEO_Startup_415.txt`.
- Nếu cập nhật bị ngắt giữa chừng, giữ nguyên tệp nhật ký giao dịch. Giải nén gói cập nhật ra một thư mục riêng, chạy `payload\V15Updater.exe`, chọn lại ZIP gốc và thư mục ứng dụng. Không chạy trình cập nhật ngay trong thư mục đích.

## Kiểm tra và biên dịch

- Chạy `source\BUILD_APP_415.cmd` bằng .NET Framework x64 để tạo riêng `build\V15VoiceStudio.exe`.
- [Kiểm thử Windows 4.1.5](https://github.com/caoducanh2741991-dot/beo/actions/workflows/windows415.yml). Chỉ chạy bộ thử trên máy GitHub tạm thời. Dữ liệu trong qa415/tests chỉ dành cho kiểm thử.
- So sánh tốc độ đọc lại PCM của cùng bốn đoạn đã lưu trên 4.1.4 và 4.1.5. Kết quả không đại diện cho tốc độ tạo giọng lần đầu.


## Lite 4.1.14 — Kokoro queue
The update preserves 4.1.13's pinned Kokoro CPU/CUDA, Piper and VOICEVOX runtime/model payloads. Fresh SRT rendering is now shared by Studio and Queue, bypasses natural WAV and fitted-cue checkpoints, and explicitly reruns selected completed items without overwriting previous outputs. Queue Kokoro preloading and scoped GPU file retention preserve the opt-in CUDA worker. Origin summaries and loudness phase timings are measured in every report. No claim of a new RTX hardware test is made by Windows CI.

If the optional breath sample folder is absent, Auto continues without inserted samples and writes a warning; invalid custom samples still fail explicitly.

## 5.0 (đang kiểm thử)
Tích lũy 4.1.14; lên thẳng từ 4.1.13. Giao diện một trang Tạo voice + hàng đợi, chi tiết file, thông báo ngắn, thanh CPU/RAM/GPU/VRAM. Không đổi model/runtime/logic render.
Manifest 5.0.0 tương ứng assembly 5.0.0.0 để updater cũ so sánh Major/Minor/Build chính xác. UI hiển thị 5.0.

## 5.1 — kiểm thử hiệu năng cân âm lượng
Nền tảng 5.0 (commit c692f50766be61adfed95e8297b5a1f051647b92).
Cân âm lượng EBU R128 dùng chế độ loudnorm tuyến tính của FFmpeg đi kèm (không cần bộ lọc ebur128/alimiter bổ sung), áp gain PCM theo khối khi có đủ khoảng peak/LRA, xác minh LUFS/true peak ở 192 kHz và số sample trước khi xuất; nếu không đạt, dùng nguyên đường loudnorm 2 lượt 5.0. Giữ số sample, tần số, timecode, tất cả nguồn giọng và dữ liệu người dùng.
Không thay đổi giao diện hay chạy nhiều model GPU song song. Tối ưu hàng đợi song song hậu kỳ cần một vòng kiểm thử độc lập, chưa triển khai.
Biên dịch bằng source/BUILD_APP_510.cmd. Windows CI đối chứng với ZIP 5.0 đã phát hành, đo cả Logan SRT không cache và cùng PCM trước/sau.
