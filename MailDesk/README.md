# MailDesk 1.0.1 cho Outlook Classic

Máy chủ web nội bộ và bộ gửi thư trong một ứng dụng Windows. Bạn có thể hẹn giờ, gửi hằng ngày hoặc cho ứng dụng khác kích hoạt mẫu thư đã duyệt. Khi đến hạn, MailDesk gọi lệnh gửi của Outlook trên máy chủ.

**[Tải MailDesk.exe](https://github.com/bnt1993/Built-app/raw/refs/heads/main/MailDesk/MailDesk.exe)** · [Mã kiểm tra SHA-256](SHA256SUMS)

## Cập nhật từ 1.0 nếu gặp lỗi xác nhận tài khoản

1. Vào **Hàng đợi → Tạm dừng**. Nhấp phải biểu tượng MailDesk ở khay hệ thống Windows, chọn **Thoát MailDesk**. Đóng tab web chưa thoát chương trình.
2. Tải và thay thế EXE ở vị trí cũ. Giữ nguyên thư mục dữ liệu trong `%LOCALAPPDATA%\MailDesk`. Mở Outlook Classic rồi mở MailDesk bằng cùng tài khoản Windows.
3. Vào **Cài đặt → Kiểm tra Outlook**. Tính năng này chỉ tạo thư trống trong bộ nhớ để xác minh tài khoản, không gửi hoặc lưu thư và không đổi cài đặt. Với một tài khoản duy nhất đã khớp địa chỉ, MailDesk có thể dùng mặc định của Outlook. Nếu có nhiều tài khoản, ứng dụng phải kiểm tra được đúng địa chỉ trên thư mới. Trường hợp chọn sai sẽ bị chặn trước lệnh gửi.
4. Nếu kết quả màu xanh, kiểm tra Hộp thư đi và Thư đã gửi. Thư cũ đang chờ thử lại do lỗi “Không xác nhận được tài khoản Outlook” sẽ được giữ ở **Lịch sử → Lỗi** cùng tệp đính kèm. Nếu thư chưa đi và bạn vẫn muốn gửi, mở thư đó và chọn **Thử lại** một lần. Kiểm tra hàng đợi và bấm **Tiếp tục** khi sẵn sàng. Không tạo thêm bản sao.
5. Nếu kết quả màu đỏ, kiểm tra địa chỉ gửi chính trong Outlook Classic ở **File → Account Settings → Account Settings → Email**. Địa chỉ gửi có thể khác địa chỉ nhận. Nếu cần hỗ trợ, chỉ chia sẻ thông báo lỗi đã che dữ liệu nội bộ.

## Dùng lần đầu

1. Trên Windows 10/11 có .NET Framework 4.8 trở lên, mở **Outlook Classic** bằng tài khoản Windows thường dùng. Lưu file EXE ở một thư mục cố định rồi mở bằng cùng tài khoản. Không cần cài Python hoặc nhập mật khẩu Outlook vào MailDesk. Bản portable chưa ký số. Nếu công ty chặn file, hãy nhờ IT kiểm tra trước khi sử dụng.
2. Trình duyệt tự mở bảng điều khiển. Chọn **Soạn thư thử** hoặc một mẫu bàn giao ca, báo cáo tồn kho, nhắc việc. Điền địa chỉ của mình, chọn **Xem trước** rồi **Chạy thử**. Kiểm tra **Lịch sử**. Chế độ này mô phỏng hàng đợi, không gọi Outlook.
3. Để gửi thật, vào **Cài đặt**. Nhập đúng địa chỉ SMTP chính của tài khoản đã có trong Outlook. Chọn **Kiểm tra Outlook** để xác minh. Ban đầu, danh sách người nhận chỉ nên có email của bạn. Bật **Gửi thật qua Outlook**, lưu và xác nhận. Nếu có thư đang chờ, hoàn tất hoặc hủy chúng trước khi đổi chế độ.
4. Tạo một thư mới gửi cho mình, chọn **Gửi qua Outlook** rồi kiểm tra Hộp thư đến và Thư đã gửi. Lệnh này đưa thư vào hàng đợi, không cần bấm Send lần nữa trong Outlook nếu chính sách công ty cho phép. Nếu có cảnh báo bảo mật, hãy kiểm tra với IT. Sau khi thử thành công, thêm các địa chỉ cần thiết vào danh sách được phép.
5. Giữ máy thức, phiên Windows đăng nhập, Outlook và MailDesk đang chạy. Đóng tab trình duyệt vẫn xử lý thư. Nhấp đúp biểu tượng MailDesk ở khay hệ thống hoặc chạy lại EXE để mở trang quản trị. Nhấp phải để thoát. Tùy chọn chạy lúc đăng nhập chỉ khởi động MailDesk.

Trang quản trị chỉ ở máy chủ trên 127.0.0.1 cổng 8743. Mở từ ứng dụng để cấp phiên hợp lệ. Không chia sẻ liên kết quản trị, khóa máy khi rời chỗ. MailDesk dùng Outlook Classic qua COM, không chạy dưới dạng Windows Service và không hỗ trợ New Outlook.

## Soạn thư và lịch

- Điền To, Cc và Bcc bằng địa chỉ đầy đủ, ngăn cách bằng dấu chấm phẩy. Tối đa 20 địa chỉ khác nhau mỗi thư. Khi gửi thật, cả ba trường đều được đối chiếu với danh sách được phép.
- Nội dung hỗ trợ văn bản hoặc bố cục HTML dựng sẵn. Dùng `{{ngay}}` và `{{gio}}` cho ngày, giờ theo lịch của máy chủ. Thời gian trên máy nhân viên không ảnh hưởng lịch.
- Gửi ngay hoặc hẹn một lần có thể kèm một tệp XLSX, DOCX, PDF, PNG, JPG, CSV hoặc TXT tối đa 8 MB. Chỉ dùng tệp tin cậy. Lịch hằng ngày dùng nội dung không kèm tệp để tránh gửi lại dữ liệu cũ.
- Chọn **Hàng đợi** để tạm dừng xử lý, tiếp tục hoặc mở từng thư và hủy lịch. Thư đã được chuyển cho Outlook không thể hủy từ MailDesk. Thay đổi mẫu không sửa các thư đã xếp lịch.
- Giới hạn 100 thư đang chờ và 300 mục lịch sử gần nhất. Lịch hằng ngày bỏ qua ngày đã qua. Thư quá hạn hơn hai tiếng được đánh dấu lỗi để kiểm tra.

| Trạng thái | Việc cần làm |
| --- | --- |
| Đã chạy thử | Không phát sinh email thật. Tạo thư mới sau khi đổi chế độ. |
| Chờ thử lại | Kiểm tra Outlook, tài khoản và mạng. Lỗi tạm thời trước lệnh gửi được tự thử lại sau 15, 60 và 300 giây. |
| Đã chuyển Outlook | Outlook đã nhận lệnh. Kiểm tra Hộp thư đi, Thư đã gửi và thư báo lỗi nếu cần xác nhận việc phát thư. |
| Lỗi | Chưa gọi lệnh gửi. Sửa nguyên nhân và chọn Thử lại để tạo một lần gửi mới. |
| Cần kiểm tra | Có thể thư đã đi. Đối chiếu Outlook trước khi tạo lại. Mục này không tự gửi lại và dừng lịch lặp liên quan. |

## Cho máy khác trong LAN sử dụng

LAN mặc định tắt. Chỉ bật trên mạng riêng đã được công ty cho phép.

1. Vào **Mẫu thư → Tạo mẫu**, nhập người nhận và nội dung. Nếu cần nhận ghi chú từ nhân viên, đặt `{{ghichu}}` trong phần nội dung. Tick cho phép kích hoạt qua LAN. Mọi người có mã đều xem được các mẫu đã chia sẻ, gồm To và Cc. Bcc chỉ hiện cho quản trị viên. Duyệt lại các mẫu trước khi bật gửi thật.
2. Vào **Mạng nội bộ**, chọn IPv4 riêng của máy chủ rồi bật LAN. Dùng đúng địa chỉ HTTPS ứng dụng hiển thị, cổng 8744. MailDesk chỉ lắng nghe trên IP đã chọn và nhận kết nối từ IPv4 riêng. Không mở cổng ra Internet.
3. Tải chứng chỉ công khai và nhờ IT đối chiếu vân tay SHA-256 trên máy chủ, thiết lập tin cậy theo chính sách công ty và cho phép truy cập cổng từ các máy được duyệt nếu cần. Không bỏ qua cảnh báo chứng chỉ. Chứng chỉ tự ký riêng cho IP có hạn một năm. Đổi IP hoặc cấp lại chứng chỉ cần xác minh lại. Tắt LAN sẽ xóa chứng chỉ và thu hồi tất cả mã.
4. Cấp mã riêng cho từng người hoặc ứng dụng. Mã chỉ hiện một lần. Gửi địa chỉ và mã qua kênh bảo mật. Thu hồi mã khi không cần nữa. Thư đã xếp hàng phải được hủy riêng nếu cần.
5. Nhân viên đăng nhập bằng mã ở địa chỉ LAN, chỉ có thể kích hoạt mẫu đã chia sẻ và xem thư do mã đó tạo. Họ không thể sửa người nhận, đính kèm, đặt lịch hay thay đổi cài đặt. Mỗi mã giới hạn 5 yêu cầu mới trong 10 phút và 30 yêu cầu trong 24 giờ.

## Kích hoạt từ ứng dụng khác

Gọi HTTP/1.1 `POST /api` trên địa chỉ HTTPS của máy chủ đã được xác minh. Dùng `Content-Type: application/json`, `Authorization: Bearer <mã riêng>`, thân JSON UTF-8 có Content-Length, tối đa 16 KiB. Tích hợp trong backend của ứng dụng. Không nhúng mã vào JavaScript công khai. Không hỗ trợ gọi khác nguồn từ trình duyệt.

Gửi `{"action":"state"}` để xem chế độ, mẫu được chia sẻ và trạng thái các thư của mã hiện tại. Ví dụ kích hoạt khi hoàn tất một lần bàn giao trong chế độ thử:

```json
{
  "action": "trigger",
  "mode": "test",
  "template": "THAY_BANG_ID_MAU_DA_CHIA_SE",
  "key": "handover-20261226-ca1-001",
  "note": "Đã đối chiếu số lượng cuối ca."
}
```

`mode` phải khớp chế độ trên máy chủ. Chỉ đổi thành `live` khi muốn gửi thật. Bỏ `note` nếu mẫu không có `{{ghichu}}`. Giữ nguyên `key` khi thử lại cùng sự kiện, dùng khóa mới cho mỗi sự kiện mới (12–96 ký tự chữ, số, gạch nối hoặc gạch dưới). Máy chủ giữ mã chống trùng theo người gọi trong 30 ngày. Kết quả `ok` kèm `id` xác nhận đã xếp hàng. Nếu `duplicate` là true, yêu cầu đã có trước đó.

## Dữ liệu và kiểm thử

- Dữ liệu ở `%LOCALAPPDATA%\MailDesk`. Trạng thái, khóa riêng TLS và tệp đính kèm lưu bằng Windows DPAPI theo tài khoản hiện tại. Tệp đính kèm được giải mã tạm khi giao cho Outlook và được dọn sau xử lý. Thư lỗi trước lệnh gửi có thể giữ tệp để thử lại. Outlook quản lý các bản sao của nó.
- Không đưa thư mục dữ liệu, mã truy cập hay thông tin nội bộ lên GitHub. Hãy tắt tự khởi động và thoát từ khay hệ thống trước khi di chuyển hoặc gỡ ứng dụng. Không xóa thư mục dữ liệu nếu còn lịch hoặc cần lịch sử.
- Kiểm tra bản có sẵn bằng `./test.ps1` trong Windows PowerShell tại thư mục MailDesk. Biên dịch lại bằng `./build.ps1` rồi kiểm tra bằng `./test.ps1 -Directory dist`. Bản tự biên dịch ở `dist` có mã SHA-256 riêng.
- Các bài kiểm tra dùng thư mục tạm, kiểm tra HTTP, phân quyền, giới hạn gửi, lịch, chống trùng và phục hồi. Bộ gửi được mô phỏng. Vẫn cần thử với Outlook Classic và mạng công ty trước khi triển khai.
