# Tài liệu JSON API

## API

Nếu khởi động BBDown ở chế độ server, BBDown sẽ khởi động một http server tại máy cục bộ, server này có các API sau:

### Lấy danh sách tác vụ
**Endpoint:** `/get-tasks/`

**Method:** GET

**Mô tả:** Lấy danh sách tất cả tác vụ, bao gồm tác vụ đang chạy và tác vụ đã hoàn thành.

**Response:** `DownloadTaskCollection` dạng JSON.

### Lấy danh sách tác vụ đang chạy
**Endpoint:** `/get-tasks/running`

**Method:** GET

**Mô tả:** Lấy danh sách tất cả tác vụ đang chạy.

**Response:** `List<DownloadTask>` dạng JSON, danh sách tác vụ đang chạy.

### Lấy danh sách tác vụ đã hoàn thành
**Endpoint:** `/get-tasks/finished`

**Method:** GET

**Mô tả:** Lấy danh sách tất cả tác vụ đã hoàn thành.

**Response:** `List<DownloadTask>` dạng JSON, danh sách tác vụ đã hoàn thành.

### Lấy tác vụ cụ thể
**Endpoint:** `/get-tasks/{id}`

**Method:** GET

**Mô tả:** Lấy thông tin chi tiết của một tác vụ cụ thể, dựa trên AID của video.

**Parameters:**
- `{id}` (tham số đường dẫn): AID của video

**Response:** Nếu tìm thấy tác vụ khớp, sẽ trả về `DownloadTask` dạng JSON. Nếu không tìm thấy, sẽ trả về 404 Not Found.

### Thêm tác vụ
**Endpoint:** `/add-task`

**Method:** POST

**Mô tả:** Thêm tác vụ mới vào danh sách tác vụ.

**Request Body:** Thông tin tác vụ dạng JSON, cần tuân theo cấu trúc dữ liệu `MyOption`. Không cần cung cấp tất cả các trường trong MyOption, chỉ cần có trường `Url` là đủ.

**Response:**
- Nếu yêu cầu hợp lệ và thêm tác vụ thành công, sẽ trả về 200 OK.
- Nếu yêu cầu không hợp lệ, sẽ trả về 400 Bad Request, kèm thông báo lỗi `"Đầu vào không hợp lệ"`.

### Xóa các tác vụ đã hoàn thành
**Endpoint:** `/remove-finished`

**Method:** GET

**Mô tả:** Xóa tất cả các tác vụ đã hoàn thành

**Response:**
- Trả về 200 OK.

### Xóa các tác vụ thất bại
**Endpoint:** `/remove-finished/failed`

**Method:** GET

**Mô tả:** Xóa tất cả các tác vụ đã hoàn thành nhưng thất bại (`IsSuccessful == false`)

**Response:**
- Trả về 200 OK.

### Xóa tác vụ đã hoàn thành cụ thể
**Endpoint:** `/remove-finished/{id}`

**Method:** GET

**Mô tả:** Xóa một tác vụ đã hoàn thành cụ thể, dựa trên AID của video.

**Parameters:**
- `{id}` (tham số đường dẫn): AID của video

**Response:**
- Bất kể có tìm thấy tác vụ với ID tương ứng hay không, đều trả về 200 OK.

## Cấu trúc dữ liệu

### Cấu trúc dữ liệu `DownloadTask`
Cấu trúc dữ liệu `DownloadTask` biểu diễn thông tin của một tác vụ tải xuống.

**Thuộc tính:**
- `Aid` `<string>`: Aid được phân tích từ video, dùng làm định danh duy nhất cho tác vụ đang tải, cho phép trùng lặp trong các tác vụ đã hoàn thành
- `Url` `<string>`: URL khi yêu cầu tác vụ tải, không nhất thiết phải là URL đầy đủ, các định dạng `av|bv|BV|ep|ss` mà dòng lệnh hỗ trợ đều có thể sử dụng ở đây.
- `TaskCreateTime` `<long>`: Thời gian tạo tác vụ, Unix timestamp, chính xác đến giây, múi giờ cục bộ.
- `Title` `<string?>`: Tiêu đề của video.
- `Pic` `<string?>`: Link ảnh bìa của video.
- `VideoPubTime` `<long?>`: Thời gian phát hành video, Unix timestamp, chính xác đến giây.
- `TaskFinishTime` `<long?>`: Thời gian hoàn thành tác vụ, Unix timestamp, chính xác đến giây, múi giờ cục bộ.
- `Progress` `<double>`: Tiến độ tải xuống của tác vụ, là số thập phân trong khoảng 0-1.
- `DownloadSpeed` `<double>`: Tốc độ tải, đơn vị Byte/s. Khi đang tải là tốc độ thực tế lần cập nhật cuối, sau khi hoàn thành là tốc độ trung bình.
- `TotalDownloadedBytes` `<double>`: Tổng số byte (Byte) đã tải, số sau khi hoàn thành sẽ nhỏ hơn kích thước file thực tế một chút.
- `IsSuccessful` `<bool>`: Đánh dấu tác vụ có hoàn thành thành công hay không.

### Cấu trúc dữ liệu `DownloadTaskCollection`
Cấu trúc dữ liệu `DownloadTaskCollection` chứa hai danh sách, lần lượt biểu diễn các tác vụ đang chạy và các tác vụ đã hoàn thành.

**Thuộc tính:**
- `Running` `<List<DownloadTask>>`: Danh sách chứa các tác vụ đang chạy, mỗi phần tử là cấu trúc dữ liệu `DownloadTask`.
- `Finished` `<List<DownloadTask>>`: Danh sách chứa các tác vụ đã hoàn thành, mỗi phần tử là cấu trúc dữ liệu `DownloadTask`.

### Cấu trúc dữ liệu `MyOption`

Tham khảo [BBDown/MyOption.cs](./BBDown/MyOption.cs). Các thuộc tính gần như tương ứng 1-1 với tham số dòng lệnh, điền giá trị tương ứng như khi sử dụng dòng lệnh. Cấu trúc này sẽ thay đổi theo phiên bản, vui lòng tham khảo file tương ứng với phiên bản cụ thể.

### Lưu ý
- Do hạn chế về tần suất báo cáo tiến độ tải của BBDown, `TotalDownloadedBytes` sẽ thấp hơn một chút so với file thực tế đã tải, khoảng bằng dung lượng tải trong 1 giây, nếu file rất nhỏ thì sai số sẽ lớn hơn.
- Cơ chế nội bộ hiện tại của BBDown chưa có cách tốt để hủy một tác vụ tải riêng lẻ, do đó hiện tại sau khi gửi tác vụ chỉ có thể chờ tác vụ thất bại hoặc hoàn thành.
- Hiện tại server không giới hạn số lượng tác vụ tải đồng thời, nếu thêm tác vụ liên tục trong thời gian ngắn sẽ có nhiều tác vụ chạy đồng thời, cần chú ý để không làm cạn kiệt tài nguyên. Tương lai sẽ xem xét thêm hàng đợi tải.

### Ví dụ sử dụng

#### Thêm tác vụ bằng mã BV

```shell
curl -X POST -H 'Content-Type: application/json' -d '{ "Url": "BV1qt4y1X7TW" }' http://localhost:58682/add-task
```

#### Tải vào thư mục chỉ định

Windows:
```shell
curl -X POST -H 'Content-Type: application/json' -d '{ "Url": "BV1qt4y1X7TW", "FilePattern": "C:\\Downloads\\<videoTitle>[<dfn>]" }' http://localhost:58682/add-task
```

Unix-Like:
```shell
curl -X POST -H 'Content-Type: application/json' -d '{ "Url": "BV1qt4y1X7TW", "FilePattern": "/Downloads/<videoTitle>[<dfn>]" }' http://localhost:58682/add-task
```
