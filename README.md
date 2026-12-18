# Hanzi Quest

Ứng dụng WPF học tiếng Trung giản thể bằng tiếng Việt. Bản 0.1.1 dành cho người mới, gồm 12 bài nhập môn và 8 bài giao tiếp mở đầu HSK 1. Các bài giao tiếp chưa bao phủ trọn đề cương thi HSK 1.

[Tải bộ cài Windows x64](https://github.com/ngadaica/ChingChongLearn/releases/download/v0.1.1/HanziQuest-0.1.1-win-x64.msi) · [Tải bản portable](https://github.com/ngadaica/ChingChongLearn/releases/download/v0.1.1/HanziQuest-0.1.1-portable-win-x64.zip)

![Trang chủ Hanzi Quest](docs/Trang-chu.png)

## Bắt đầu

Trên Windows 10/11 x64, mở `HanziQuest-0.1.1-win-x64.msi` để cài cho tài khoản hiện tại. Khởi chạy Hanzi Quest từ Desktop hoặc Start. Bộ cài kèm .NET và dữ liệu học ngoại tuyến. Gỡ trong Settings → Apps. Tiến độ nằm riêng trong thư mục hồ sơ người dùng.

Để dùng bản portable, giải nén toàn bộ tệp ZIP rồi mở `HanziQuest.exe`. Giữ nguyên thư mục Assets và Data cạnh tệp chạy. Bản phát hành có kèm .NET. Có thể mở solution `ChingchongLearn.sln` bằng Visual Studio có .NET 9 và workload phát triển ứng dụng desktop .NET.

1. Chọn **Bắt đầu học**, nghe mẫu rồi đọc theo. Có thể bấm Pinyin để che hoặc hiện cách đọc.
2. Chọn **Thu âm** nếu muốn tự so sánh với mẫu. Dừng bằng nút hoặc sau 6 giây. Bản thu được giữ tạm trong RAM. Không có chấm phát âm tự động.
3. Sửa hết các câu sai để hoàn thành bài. Câu trả lời đúng được 5 XP. Hoàn thành một bài lần đầu được thêm 20 XP. Mỗi 100 XP tăng một cấp nhân vật.
4. Mở **Ôn tập** để xem lại từ đến hạn, từ từng nhầm và từ đã đánh dấu. Với từ trả lời sai, ứng dụng cho thử lại rồi hẹn ôn sau 10 phút. Các khoảng ôn tiếp theo là 1, 3, 7, 14, 30 và 60 ngày. Lịch này dùng quy tắc cố định.
5. Vào **Trò chơi** để thử hội thoại, ghép thẻ, nghe từ, đoán thanh hoặc ghép câu. Trong **Luyện viết**, hãy bắt đầu ở chấm đỏ. Ứng dụng so đường đi với mẫu theo thứ tự từng nét. Đây là bài tập đồ chữ có gợi ý.

Nội dung bài học trong `ChingchongLearn/Data/lessons.json`, hội thoại trong `dialogue.json`. Đáp án đúng đứng đầu danh sách trong dữ liệu, giao diện trộn thứ tự. Tên tệp MP3 khớp với chuỗi chữ Hán không có dấu câu. Giữ nguyên thứ tự và mã bài, từ khi cập nhật do các lượt đang học dùng chỉ số của nội dung.

Tiến độ được lưu cục bộ trong `%LOCALAPPDATA%\HanziQuest\study.db`. Đóng app trước khi sao lưu. Không cần mạng để học.

## Kiểm tra và đóng gói

Chạy trên Windows với .NET SDK 9 tại thư mục solution.

```powershell
dotnet build ChingchongLearn.sln
# Tạo bộ cài MSI bằng WiX 5
./installer/Build.ps1
# Kiểm tra và tạo bản chạy trực tiếp
dotnet run --project StudyChecks/StudyChecks.csproj
dotnet publish ChingchongLearn/ChingchongLearn.csproj -o HanziQuest -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None
```

StudyChecks dùng hồ sơ thử riêng trong thư mục tạm. Chương trình mô phỏng trả lời qua các nút WPF, kiểm tra dữ liệu nét, giải mã âm thanh, lưu, sửa lỗi, lịch ôn và thưởng XP. Phần cứng micro và loa cần kiểm tra riêng.

## Nguồn tài nguyên

Xem `ChingchongLearn/Data/NOTICES.txt` và `ChingchongLearn/Data/ARPHICPL.TXT`.


