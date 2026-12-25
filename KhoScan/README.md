# KhoScan 1.0

Tra cứu vật tư trên Windows 10 hoặc 11. Ứng dụng dùng Microsoft Edge hoặc Google Chrome để mở giao diện trong cửa sổ riêng, không cần máy chủ.

## Cài đặt

1. Tải [KhoScan-Setup.exe](./KhoScan-Setup.exe) bằng nút Download raw file và chạy tệp. Bản cài đặt chưa ký số.
2. Mở KhoScan từ Start hoặc biểu tượng trên Desktop. Cài đặt theo tài khoản Windows hiện tại.
3. Để gỡ, mở Settings → Apps, tìm KhoScan và chọn Uninstall.

## Quét mã

Chọn **Tải lên Excel**, chọn tệp .xlsx hoặc .xlsm, trang tính và dòng bắt đầu, rồi nhấn **Áp dụng**. Định dạng cột F là văn bản để giữ số 0 đầu. Quét bằng máy USB hoặc Bluetooth ở chế độ bàn phím với phím kết thúc Enter hoặc Tab. F2 đưa con trỏ về ô quét.

Ví dụ `DEMO;A;0000101;X;1/1;` dùng mã `0000101` sau dấu chấm phẩy thứ hai để dò cột F, hiển thị mã SAP từ A, vị trí từ AI và số lượng `1/1` sau dấu thứ tư. Bỏ qua trường X. Nếu một mã có nhiều kết quả, mở chi tiết để xem từng dòng.

File Excel và lịch sử chỉ nằm trong phiên đang mở. **Xuất Excel** trước khi đóng ứng dụng. Số lượng dạng 1/1, 2/2 được ghi dưới dạng văn bản. Có thể dùng nút **Quét thử mã mẫu** mà không cần file.

## Biên dịch

Bản x64 trong thư mục này chứa cả chương trình mở và giao diện HTML. Bộ cài ghi hai tệp vào `%LOCALAPPDATA%\KhoScan`, tạo lối tắt trên Desktop và trong Start, đăng ký mục gỡ cài đặt theo người dùng hiện tại. Kiểm tra SHA-256 bằng PowerShell với `Get-FileHash .\KhoScan-Setup.exe` và đối chiếu với [SHA256SUMS](./SHA256SUMS).

Để tạo lại bản x64 trên Linux, dùng GCC 14 cho x86-64, GNU binutils hỗ trợ i386pep, libLLVM 19 và Python 3. Chạy `python3 native/build.py` từ thư mục KhoScan. Mã nguồn nằm trong [native](./native). Lệnh này biên dịch chương trình mở rồi đóng gói cùng KhoScan.html vào KhoScan-Setup.exe.

Ngoài ra, có thể tạo bản dùng Inno Setup trên Windows bằng Inno Setup 6 và `.\build.ps1`. Trình biên dịch C# đi kèm .NET Framework 4.x. Bản này nằm ở `dist\KhoScan-Setup.exe`. Chỉ cài một trong hai bản. Tệp HTML chứa các tài nguyên, mã nguồn giao diện và giấy phép của Inter và Lucide.
