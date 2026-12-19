# Bàn giao BÉO Voice Studio Lite 4.1.4

## Tiếp tục từ đâu

Dùng thư mục source của gói này làm mốc cho ứng dụng Windows. 63 tệp C# và biểu tượng được trích nguyên byte từ tools/src414 trong BEO_Khoi_phuc_414_412.zip. Người dùng đã xác nhận bản 4.1.4 mở được trên Windows và khôi phục bài TXT gần nhất. Chưa xác nhận kết quả render thực trên máy người dùng. Đây là gói mã nguồn, không đưa vào nút Cập nhật từ ZIP.

Kho gốc https://github.com/caoducanh2741991-dot/beo
Mốc main tra cứu khi bàn giao 4cf50acc765917cda719b7a81640047814b6f076
Bản phát hành gốc https://github.com/caoducanh2741991-dot/beo/releases/tag/v4.1.2

Chưa đưa 4.1.4 lên GitHub trong phiên này. Xác minh lại nhánh và quyền của tài khoản nhận. Khi tích hợp, so sánh trước với mã đang có, giữ lại các tệp khác của kho. Bản 4.1.2 dùng để đối chiếu là BEO_CODE_412.zip của người dùng kèm biểu tượng. Không giả định mọi tệp trên main vẫn giống bản này.

## Sáu tệp thay đổi so với 4.1.2

- App.cs ghi lỗi khởi động vào %TEMP%\BEO_Startup_414.txt và hiển thị thông báo, cập nhật phiên bản.
- BeoBrand.cs cập nhật tên phiên bản.
- BeoWorkspace.cs đo chiều rộng nút điều hướng và chỉnh chiều cao các hàng trong hàng đợi.
- FastVoiceControls.cs đặt gợi ý giọng và sóng âm theo vị trí thực của wavePanel để tránh chiếm hàng của bảng lời thoại.
- WorkflowControls.cs thu gọn phần mô tả chế độ đọc nguyên lời.
- WorkflowReports.cs cập nhật phiên bản trên báo cáo.

changes/412-to-414.patch chỉ dùng khi cần đối chiếu hoặc áp dụng trên nền 4.1.2 khớp. Các thay đổi đã có trong source. Không áp dụng lần hai.

## Biên dịch và cập nhật

Chạy source/BUILD_APP_414.cmd trong bản giải nén riêng trên Windows có trình biên dịch .NET Framework 4.x x64. Script này được tách từ lệnh biên dịch trong gói cứu hộ, đổi đường dẫn đầu ra sang build/V15VoiceStudio.exe. Chỉ tạo ứng dụng. Không cài, không đóng gói updater, không chứa model, runtime, danh mục giọng thật hay khóa truy cập. Cần bộ dữ liệu cài sẵn để tạo giọng.

4.1.3 từng không hiện cửa sổ trên máy người dùng, chưa xác định nguyên nhân. Giữ giao diện 4.1.4 làm mốc. Công cụ cứu hộ sao lưu và thay riêng V15VoiceStudio.exe, không đồng bộ thư mục source hoặc V15Updater.exe trên máy. Vì vậy source trên máy có thể vẫn là 4.1.3. recovery/Recover.cs chỉ để tham khảo. Gói cứu hộ dùng trình biên dịch Windows nếu có và có EXE Mono dự phòng. Chưa xác định máy người dùng đã chạy bản biên dịch nào.

Để phát hành lần sau, lấy updater và quy trình đóng gói từ kho gốc, rà soát các số phiên bản cố định, manifest và đường dẫn trước khi build. Ưu tiên Thiết lập → Cập nhật từ ZIP trên máy đã cài. Kiểm tra bộ cài mới riêng. Không ghi đè model, runtime, giọng clone, cache, hàng đợi và dữ liệu cá nhân. Giữ phương án khôi phục ngoài ứng dụng.

## Bằng chứng và việc còn lại

Hai nhóm thử nghiệm giao diện 4.1.4 đã đạt 28 và 11 kiểm tra trên Mono/Linux với Xvfb. Tên lớp kiểm thử giữ số 412, điều kiện phiên bản đã cập nhật lên 4.1.4. Thư mục tests chứa mã, log và danh mục giả dùng cho kiểm thử, không dùng danh mục này khi phát hành. Mở bình thường thấy cửa sổ cả 4.1.4 và 4.1.2. Phép chụp riêng --smoke-ui trên Mono bị timeout với 4.1.4 và lỗi GDI+ với 4.1.2 khi DrawToBitmap. Chưa có kết quả thành công cho phép thử này. Không dùng các con số của 4.1.2 hoặc 4.1.3 để chứng nhận 4.1.4.

Trước bản mới, kiểm tra mở từ shortcut, nhập TXT/SRT, nghe thử, render thật, giữ nguyên lời, một/hai giọng, timeline, một báo cáo mỗi file, hàng đợi, cache và khởi động lại sau cập nhật trên Windows. Kiểm tra cỡ chữ 100/110/125%, mô tả giọng bị cắt, thanh cuộn lồng nhau và vùng sóng âm trống. Đo tốc độ, RAM và dung lượng trước khi tối ưu. Không bật lại AI tự sửa lời. Chưa kiểm chứng RTX 2070 hay clone thật trong phiên này.
