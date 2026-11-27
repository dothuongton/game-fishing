# Đặc tả phát triển Unity cho Câu Cá Vạn Cân

**Phiên bản 0.5 · 25/11/2026 · Đặc tả triển khai và nghiệm thu**

Game câu cá 3D màn hình ngang cho Android và iOS. Người chơi chọn điểm câu, bắt cá, bán lấy xu và nâng cấp trang bị. **Bản đầu chơi đơn offline ngay từ lần mở đầu tiên. Mô phỏng, giao dịch và tiến trình chạy trên thiết bị.** Bản phát hành có sáu điểm câu, mở tự động ở cấp hồ sơ 1, 5, 10, 15, 20 và 25. Bản nội bộ dùng M01–M02 để kiểm chứng luồng. Quảng cáo và gói xu tiền thật để sau bản đầu.

Đội UI, gameplay và QA dùng các quy tắc dưới đây. Tên điểm câu và các mốc 5–25 lấy từ ảnh. Mốc 1 cho Ao Yên Bình suy ra từ trạng thái khả dụng ở cấp 1. Số cân bằng và cách kéo cá là thiết kế ban đầu để mô phỏng và playtest.

## 1. Đánh giá ảnh và các vấn đề cần xử lý

| Ảnh | Quan sát | Vấn đề và quyết định |
|---|---|---|
| [H1 · IMG_0565](references/IMG_0565.jpg) | Sảnh đường phố, nhân vật trên xe, XP 0/90, thể lực 102/102, xu, tổng kg, tổng xu tích lũy, nút Đi câu cá. | Giữ cảnh nhân vật đi trên đường theo yêu cầu. Ưu tiên Đi câu cá. Đưa tổng xu vào ví và tổng kg vào thống kê, dành thanh trên cho các chỉ số cần xem nhanh. |
| [H2 · IMG_0566](references/IMG_0566.PNG), [H12 · ảnh bổ sung](references/Screenshot-2026-11-24.png) | Màn chọn điểm, thẻ Ao Yên Bình khả dụng, năm thẻ còn lại có mốc khóa. Cột “Chính” chỉ có một mục. Hàng dưới nằm sát và bị cắt ở mép khung ảnh. | Dùng màn chọn điểm riêng, lưới cuộn dọc đến hết hàng cuối, bỏ cột “Chính” khi chỉ có một nhóm. Rút mô tả dài khỏi thẻ, xem ở khu chi tiết. Giữ thứ tự địa điểm khi người chơi lên cấp. |
| [H3 · IMG_0567](references/IMG_0567.PNG) | Danh sách sáu nhân vật, hình xem trước, chỉ số 51 lực kéo, 0% chí mạng, giá nâng cấp 15K và kỹ năng ở mốc 7/15. | Cho xem trước nhân vật khóa và lý do. Ghi rõ **cấp nhân vật** trong chi tiết. Mốc kỹ năng 7/15 dùng cấp nhân vật theo thiết kế mới. Tách nhãn Đang trang bị khỏi hành động Trang bị. |
| [H4 · IMG_0568](references/IMG_0568.PNG) | Tab Cần thường, cuộn ngang, thẻ có sát thương, lực kéo, độ dài và chí mạng. | Làm rõ công dụng từng chỉ số. Thu gọn thẻ, đưa so sánh và giá đầy đủ vào chi tiết. Tầm ném tác động đến vùng nước được chọn. |
| [H5 · IMG_0569](references/IMG_0569.PNG) | Tab Cần giới hạn, giá mẫu đến 10B, có nhiều kiểu điều kiện. | Giữ tab và bố trí hai cần sưu tầm mở theo cấp và xu. Catalog bản đầu chỉ dùng điều kiện trong game. Xử lý chính xác số lớn trong kho, ví và dữ liệu lưu. |
| [H6 · IMG_0570](references/IMG_0570.PNG), [H7 · IMG_0571](references/IMG_0571.PNG) | “Loại 10 kg” chứa cá 25 kg. “Loại 10.000 kg” chứa cá 125 kg và 12.000 kg. | Dùng nhóm cân nặng với ranh giới cụ thể. Bản mẫu dữ liệu phải tự gán nhóm theo kg để tránh gán sai. |
| [H8 · IMG_0572](references/IMG_0572.PNG), [H9 · IMG_0573](references/IMG_0573.PNG), [H10 · IMG_0574](references/IMG_0574.PNG) | Kho chia nhóm, có ảnh, cân nặng, tồn, đơn giá và Bán hết. Nút Bán vẫn xuất hiện khi tồn bằng 0. | Mặc định lọc cá đang có. Số 0 thì vô hiệu hóa Bán. Nút Bán toàn bộ kho có xác nhận phạm vi, số con và tổng xu. |
| [H11 · IMG_0575](references/IMG_0575.PNG) | Cài đặt Nhạc, Âm thanh, Rung và nút Khôi phục. Nút quay lại ở góc đối diện nhiều màn khác. | Thống nhất Quay lại góc trái. Dùng nhãn Đặt lại cài đặt. Áp dụng công tắc tức thì và lưu theo máy. |

![Ảnh bổ sung cho màn chọn sáu điểm câu](references/Screenshot-2026-11-24.png)

H1–H12 định danh ảnh tham chiếu trong bộ thiết kế. Ảnh tĩnh cho biết trạng thái đang hiển thị. Các ảnh gửi đến màn chọn điểm và quản lý trang bị, kho, cài đặt. Luồng tải cảnh, giật cần, kéo cá, lên cấp và phục hồi phiên được đặc tả bên dưới. Dùng mỹ thuật nguyên bản cho bản phát hành.

## 2. Phạm vi bản phát hành đầu

| Hạng mục | Nội dung bàn giao |
|---|---|
| Vòng chơi | Sảnh → chọn điểm → chi tiết → tải cảnh → thả câu → giật và kéo → kết quả → câu tiếp, đổi điểm hoặc về sảnh. Kho, bán cá, ví, nhân vật, cần, cài đặt và lưu tiến trình hoạt động xuyên suốt. |
| Địa điểm | Sáu cảnh, mỗi cảnh có nền/thumbnail, âm thanh môi trường, hồ sơ lực cá và nhóm cá riêng. Ao có hướng dẫn lần đầu. |
| Nội dung | 24 loài, bốn loài mỗi điểm. Sáu cần thường, hai cần giới hạn sưu tầm, ba nhân vật chơi được, một trong số đó được cấp khi tạo hồ sơ. |
| Hệ thống | Xu kiếm từ bán cá. Tiến trình đến cấp hồ sơ 30, mở hết điểm ở cấp 25. Thiết bị xử lý câu, thể lực, XP, mở khóa và giao dịch. |
| Ngoài phạm vi | Tài khoản trực tuyến, đồng bộ đa thiết bị, quảng cáo, xu tiền thật, PvP, bảng xếp hạng, trao đổi vật phẩm và chế độ tự câu khi đóng app. |

## 3. Tiến trình sáu địa điểm

### 3.1 Danh sách và điều kiện

| Mã | Địa điểm | Cấp | Mốc XP tích lũy | XP mỗi cá | Tầm xa cần | Đặc trưng |
|---|---|---:|---:|---:|---:|---|
| M01 | Ao Yên Bình | 1 | 0 | 30 | 4 | Bờ cỏ và nước lặng. Cá kéo đều, dùng để học giật và nhả cần. |
| M02 | Bờ Sông Xanh | 5 | 540 | 75 | 5 | Bờ sông có dòng xiết theo nhịp. Vệt nước báo đoạn lực tăng. |
| M03 | Bờ Biển Sa Mạc | 10 | 1.890 | 120 | 7 | Vịnh cát và sóng. Có cú giật ngắn, báo hiệu bằng sóng và biểu tượng. |
| M04 | Đập Thượng Lưu | 15 | 3.990 | 160 | 9 | Cảnh đập, dòng mạnh theo chu kỳ. Phân biệt rõ đoạn nguy hiểm và đoạn an toàn để kéo. |
| M05 | Hồ Mùa Thu | 20 | 6.840 | 200 | 12 | Hồ cây đổi màu. Lực kéo của cá xen kẽ giữa đoạn mạnh và đoạn chùng, thể hiện bằng thanh cảnh báo. Sức cá đã giảm giữ nguyên khi nhả. |
| M06 | Hồ Bình Minh | 25 | 10.440 | 250 | 15 | Hồ có sương và rạng đông. Cá đổi mẫu kéo tại các mốc 70% và 35% sức còn lại. |

- **Quy tắc mở** dùng `profileLevel >= minProfileLevel` từ hồ sơ đã lưu. Điểm mở tự động cùng kết quả lên cấp. Tầm gần khả dụng nếu điểm đã mở và người chơi đủ thể lực. Có thể quay lại mọi điểm trước. Cần và nhân vật là khuyến nghị cho điểm, còn tầm xa có điều kiện riêng.
- **Tách quyền và khả năng bắt đầu.** Điểm chưa đủ cấp hiện khóa. Điểm đã mở vẫn có thể có lượt chưa chốt, thiếu thể lực, đang nạp cảnh hoặc gặp lỗi lưu. Hiện riêng từng lý do. Khi chồng nhiều điều kiện, ưu tiên khóa cấp, lỗi lưu, lượt đang chạy, thiếu thể lực rồi trạng thái nạp cảnh.
- **Sau khi lên cấp**, màn Kết quả hiện trước/sau, điểm mới mở và nút Xem điểm mới bên cạnh Câu tiếp và Về sảnh. Nếu vượt nhiều mốc, hiện lần lượt các điểm vừa mở theo cấp và cho mở danh sách. Trang điểm câu dùng hồ sơ vừa cập nhật. Nhãn Mới biến mất sau khi đã xem chi tiết, lưu theo hồ sơ và map.
- **Nguồn dữ liệu.** `minProfileLevel` của sáu điểm là quy tắc tiến trình ổn định. Kiểm tra tương thích save và catalog sau cập nhật app. Lượt dở giữ thông số đã chốt tại lúc thả.
- **Giới hạn bản nội bộ** bước đầu giao M01 và M02 để kiểm chứng nhịp chơi. Bản phát hành yêu cầu đủ sáu scene hợp lệ, đủ đồ và cá từng điểm, cùng kiểm thử với mốc cấp thật.

### 3.2 XP, thể lực và kinh tế

- **XP hồ sơ.** Cấp đầu 1 tại 0 XP. Từ cấp `L` lên `L+1` cần `90 + 30 × (L−1)` XP. XP tích lũy đặt ngưỡng tuyệt đối `15 × (L−1) × (L+4)`. Bắt thành công cấp XP theo map, bất kể cá gần hay xa. Bán cá, tuột cá và bỏ lượt không tăng XP. XP dư qua cấp sau, có thể vượt nhiều mốc một lần. Tới cấp 30 thì XP dừng ở ngưỡng 14.790 và UI hiện “Cấp tối đa”.
- **Thể lực.** Khởi tạo 102/102. Thả hợp lệ trừ 6 trong giao dịch tạo lượt. Hồi 1 mỗi 180 giây, kể cả khi app đóng. Khi lên cấp cộng 24 mỗi cấp vừa vượt, giới hạn 102. Tính hồi trước khi trừ/cộng. Giữ thời gian lẻ khi dưới trần. Khi đầy, bỏ phần dư và bắt đầu chu kỳ mới ở lần tiêu hao sau. UI hiện đếm ngược đến khi đủ 6 điểm. Xem quy tắc đồng hồ tại §7.3.
- **Xu.** Khởi tạo 0. Bắt cá cộng kho và tổng kg trọn đời. Bán cá cộng xu theo `số lượng × đơn giá`. Chi xu để mua/mở và nâng cấp nhân vật. Số dư là xu hiện tại, tổng xu bán cá là tổng nguồn bán đã xác nhận, tổng kg đã câu ghi theo kết quả bắt và không giảm khi bán.
- **Nhịp kinh tế.** Với bảng XP này, người chơi bắt 18 cá thành công cho mỗi chặng khi luôn dùng điểm mới nhất. Ở tỷ lệ bắt 75%, khoảng 24 lượt tương đương 144 thể lực. Mốc cấp 5 hoàn lại tối đa 96 thể lực qua bốn lần lên cấp. Các chặng tiếp theo hoàn lại tối đa 120 qua năm lần lên cấp. Với cá phổ thông ở mỗi điểm, giá cần của điểm sau đạt được sau xấp xỉ 5–7 cá bán, trước chi tiêu khác. Đo lại tỷ lệ thành công, thời gian hồi và thời gian mở từng điểm trong playtest.
- **Đường phục hồi.** Cần khởi đầu luôn thuộc sở hữu, hiện rõ cách trang bị lại. Có thể dùng cần của điểm trước để bắt ít nhất loài phổ thông ở tầm gần của điểm mới. Cần rẻ và không có vật tư hao hụt vĩnh viễn. Khi thiếu xu hoặc thấy khó, quay lại điểm trước để câu và bán thêm.

## 4. Luồng và hành vi các màn hình

```mermaid
flowchart LR
  BOOT["Khởi động và nạp hồ sơ"] --> L["Sảnh đường phố"]
  L --> M["Đi câu cá · Chọn điểm"]
  M --> D["Chi tiết điểm và trang bị"]
  D --> P["Tải cảnh · Chuẩn bị thả"]
  P --> F["Thả · Giật · Kéo"]
  F --> R["Kết quả đã lưu"]
  R -->|Câu tiếp| P
  R -->|Xem điểm mới hoặc đổi điểm| M
  R -->|Về sảnh| L
  L --> G["Nhân vật và cần"]
  L --> S["Kho và bán cá"]
  L --> W["Ví xu"]
  L --> C["Cài đặt"]
  D --> G
  G -->|Quay lại từ chuẩn bị| D
```

### UI-00 · Khởi động và nạp hồ sơ

- Lần mở đầu tiên, kể cả ở chế độ máy bay, khởi tạo hồ sơ cục bộ với Nhân vật Tập Sự và Cần Tre. Nạp catalog đi kèm bản cài và kiểm tra schema. Các lần mở sau đọc hồ sơ hiện có.
- Sảnh hiện **Tiếp tục lượt** nếu có lượt chưa chốt và **Xem kết quả** nếu còn kết quả chưa xem. Khi tiếp tục, nạp cảnh và checkpoint từ thiết bị.
- Khi đọc hoặc ghi lỗi, hiện Thử lại. Nếu cần dùng bản sao hợp lệ gần nhất, hiển thị thời điểm bản sao và để người chơi xác nhận. Giữ hồ sơ cũ khi migration lỗi. Tiến trình gắn với bản cài trên thiết bị và có thể mất khi xóa dữ liệu hoặc gỡ app.

### UI-01 · Sảnh

- Cảnh đường phố 3D thời gian thực có chiều sâu từ phố, mặt đường, xe chở đồ câu và ánh sáng đèn lồng. Nhân vật đã trang bị cập nhật sau xác nhận. Dải thông tin gồm cấp, XP trong cấp, thể lực, xu và cài đặt. Tổng kg nằm ở thống kê hồ sơ. Nút Đi câu cá luôn mở UI-02.
- Các lối vào Nhân vật, Cần câu, Kho cá, Ví xu và Cài đặt có chữ và biểu tượng. Điểm mới mở có chấm kèm nhãn trong lối chọn điểm. Chạm thể lực hiện nguyên tắc trừ và hồi. Chạm thanh XP hiện mốc cấp tiếp theo.

### UI-02 · Chọn điểm và UI-03 · Chi tiết điểm

- Sáu thẻ theo thứ tự cấp cố định. Ba cột ở màn ngang đủ rộng và hai cột khi chiều rộng khả dụng hẹp. Thẻ có tên, ảnh, cấp yêu cầu và trạng thái. Cuộn một trục dọc, hàng cuối cuộn đến hết trên safe area. Quay lại từ chi tiết giữ vị trí chọn và cuộn. Khi đi từ điểm mới, ưu tiên cuộn đến điểm đó.
- Chạm thẻ mở chi tiết, kể cả thẻ khóa. Chi tiết hiển thị mô tả ngắn, thể lực tiêu hao mỗi lượt, nhóm cá theo vùng gần/xa, nhân vật/cần đang dùng và gợi ý cần. “Khóa · Cần cấp 10” đi cùng “Bạn đang cấp 8”. Nếu thiếu thể lực, CTA mở trang giải thích hồi và giữ vị trí.
- **Vào điểm câu** nạp cảnh và tài nguyên từ bản cài. Chỉ tạo lượt và trừ thể lực khi bấm Thả. Trong lúc nạp hiện tiến độ và nút Hủy. Hủy trả về UI-03. Tác vụ xong muộn chỉ được giải phóng hoặc giữ trong cache giới hạn. Nạp lỗi hiện Thử lại và giữ điểm đã chọn.

```text
  ‹ Sảnh                  ĐIỂM CÂU                     Cấp 5 · 84/102 ⚡
  ┌──────────────────┐ ┌──────────────────┐ ┌──────────────────┐
  │ Ao Yên Bình      │ │ Bờ Sông Xanh     │ │ Bờ Biển Sa Mạc   │
  │ Có thể vào       │ │ Mới mở · Cấp 5   │ │ Khóa · Cấp 10   │
  └──────────────────┘ └──────────────────┘ └──────────────────┘
  ┌──────────────────┐ ┌──────────────────┐ ┌──────────────────┐
  │ Đập Thượng Lưu   │ │ Hồ Mùa Thu       │ │ Hồ Bình Minh     │
  │ Khóa · Cấp 15    │ │ Khóa · Cấp 20    │ │ Khóa · Cấp 25   │
  └──────────────────┘ └──────────────────┘ └──────────────────┘
```

### UI-04 · Nhân vật và UI-05 · Cần câu

- **Nhân vật.** Danh sách có Chưa sở hữu, Đã sở hữu, Đang trang bị. Tap để xem trước, hiện điều kiện cấp hồ sơ và xu khi mua. Chi tiết có cấp nhân vật, lực kéo, tỷ lệ chí mạng, kỹ năng và mốc mở. Nâng cấp hiện chỉ số trước/sau, số dư sau mua, chi phí và lý do khi thiếu. Mức tối đa 15. Danh sách phát hành chỉ hiện ba nhân vật có dữ liệu chơi.
- **Cần câu.** Tab Thường và Giới hạn. Danh sách hiển thị tên, hình, điều kiện và trạng thái. Chi tiết so sánh cần đang dùng và cần chọn theo sát thương, lực kéo, tầm ném, hệ số chí mạng. Có thể xem trước cả khi khóa. Sau mua hiện Trang bị, giữ tab và vị trí cuộn khi quay lại. Hai cần giới hạn có tầm và hiệu năng tương đương cần cùng giai đoạn, khác ngoại hình.
- **Chuyển trang bị trước câu** quay lại đúng điểm đã chọn. Mỗi loại có một món đang trang bị. Đổi đồ có hiệu lực từ lượt thả mới. Khóa nút khi lưu, cập nhật UI sau khi giao dịch thành công.

### UI-06 · Kho, bán cá và UI-07 · Ví xu

- Mặc định tab Đang có, có tùy chọn Tất cả cá đã gặp. Cá được ghi vào danh mục đã gặp sau lần bắt đầu tiên và vẫn xem được khi bán hết. Nhóm theo cân nặng nguyên: **Dưới 50 kg**, **50–499 kg**, **500–4.999 kg**, **5.000–49.999 kg**, **Từ 50.000 kg**. Một loài thuộc đúng một nhóm từ giá trị catalog.
- Thẻ hiển thị tên, ảnh, kg mỗi con, tồn và giá xu mỗi con. Bán một loài chọn 1 đến số tồn. Nút **Bán toàn bộ kho** bao gồm mọi loài đang sở hữu, kể cả ngoài bộ lọc. Hộp xác nhận hiện tổng số con, tổng xu, số dư dự kiến và số loài ngoài bộ lọc. Khi kho trống, hiện gợi ý Đi câu cá.
- Khi xác nhận bán, kiểm tra lại số lượng, giá và phiên bản kho. Nếu có thay đổi, cập nhật tổng và yêu cầu xác nhận lại. Nếu lưu lỗi, giữ lựa chọn hợp lệ và cho thử lại. Lịch sử ví hiện số xu, lý do và thời điểm giao dịch đã lưu.
- Ví hiện số dư và tổng xu bán cá. Nút cộng trên thanh xu mở ví với hành động Bán cá. Bản phát hành đầu kiếm xu qua bán cá.

### UI-08 · Cài đặt

- Nhạc, hiệu ứng âm thanh, rung, giảm chuyển động và cấu hình đồ họa Tự động/Thấp/Chuẩn. Công tắc có nhãn bật/tắt, áp dụng ngay, giữ sau khi khởi động lại. Nhạc và hiệu ứng điều khiển các bus riêng. Rung phụ thuộc khả năng hệ điều hành. Khi tắt cả âm và rung vẫn nhận tín hiệu qua chữ/biểu tượng.
- Đặt lại cài đặt khôi phục mặc định Nhạc bật, Hiệu ứng bật, Rung bật, Giảm chuyển động tắt, Đồ họa Tự động. Tách khỏi dữ liệu hồ sơ. Quay lại đóng màn trên cùng. Trong gameplay có lối chỉnh nhanh trước khi thả hoặc ở kết quả. Nếu đang kéo, thao tác quay lại mở xác nhận bỏ lượt và chuyển điều khiển thành nhả.

### UI-09 · Câu và UI-10 · Kết quả

- Khi scene sẵn sàng, cho chọn **Tầm gần** hoặc **Tầm xa** nếu đủ tầm cần. Tầm xa khóa có lý do và ngưỡng. Hiện Điểm câu, thể lực sau thả, nút Thả câu. Lựa chọn mặc định là gần mỗi lần tải điểm, Câu tiếp giữ lựa chọn nếu còn hợp lệ.
- Sau thả, HUD hiển thị chờ cá, Giật cần khi có hiệu lệnh, rồi **Giữ để kéo**. Ba chỉ báo cùng có nhãn **Độ căng**, **Sức cá** và **Khoảng cách**. Chỉ một ngón tay nhận hành động giữ/nhả. Kỹ năng dùng nút riêng nếu đã mở. Trước lần đầu, hướng dẫn nằm cạnh phao và thanh căng, không chặn nút khi đồng hồ lượt đang chạy.
- Kết quả thành công hiện tên cá, ảnh, kg, XP cộng, thể lực đã dùng và điểm mới mở. Thất bại hiện lý do, chi phí và gợi ý. Lỗi ghi hiện “Chưa lưu được kết quả” và cho thử lại cùng lượt. Câu tiếp quay về chuẩn bị tại cùng điểm và cần Thả câu mới.

### Tiêu chuẩn hình ảnh và thao tác

Bố cục lấy đường phố đêm xanh mực và đèn màu mật ong cho sảnh. Mỗi nơi có bảng màu, đường bờ và chuyển động nước riêng. Dùng xanh ngọc cho hành động chính, vàng cho xu, đỏ cho rủi ro. Nút, chữ và icon nguyên bản cho bản phát hành. Tín hiệu giật và căng chuyển đồng thời bằng hình, chữ và âm/rung tùy cài đặt.

- Safe area áp dụng cho chữ/nút ở hai hướng ngang. Kiểm tra 4:3, 16:9, 19.5:9, 20:9 và màn có vùng khoét. Vùng chạm mục tiêu 48 dp Android hoặc 44 pt iOS. Tương phản chữ thường mục tiêu 4,5:1. Font TextMeshPro có đủ dấu tiếng Việt, hiển thị số như `12.500 kg`, `1.500.000 xu`. Số rút gọn chỉ dùng ở nơi thiếu chỗ, chi tiết luôn hiện số đầy đủ.
- Dùng CTA cố định theo điểm hoặc đặt ngoài vùng cuộn ở màn chi tiết. Focus đi theo thứ tự đọc. Popup chặn chạm xuyên. Hủy modal và nút Back cùng hành vi. Giảm chuyển động tắt rung màn và hạ parallax nhưng giữ chỉ báo gameplay.

### Chuyển hướng mỹ thuật 3D

| Màn | Quan sát từ ảnh mẫu và APK 2D | Tiêu chí cho bản 3D |
|---|---|---|
| Sảnh | Ảnh mẫu dùng cảnh đường và xe làm điểm nhìn. APK 2D thu cảnh về một khung riêng và nhân vật là hình khối tạm. | Phố đèn lồng tràn màn, có tiền cảnh và hậu cảnh. Xe, ngư dân, đạo cụ và ánh sáng dùng mesh/vật liệu 3D nguyên bản. Hồ sơ và điều hướng nằm trên HUD, chừa khoảng nhìn xe. |
| Chọn điểm | Ảnh mẫu phân biệt từng điểm bằng phong cảnh, ảnh và cấp khóa. | Thumbnail lấy từ chính cảnh 3D. Dùng tên, môi trường và mốc cấp để phân biệt, kể cả khi tối ảnh điểm khóa. |
| Câu và kết quả | APK 2D vẽ cần, dây và nhân vật bằng hình phẳng. | Camera phối cảnh nhìn từ bờ. Nhân vật có chuyển động tay, cần nối vào tay, dây nối đầu cần đến phao. Hiện mesh cá ở kết quả. HUD tránh che phao và bờ. |

Ưu tiên hình khối cách điệu, vật liệu rõ và phối cảnh dễ đọc trên màn nhỏ. Cảnh 3D dùng chung hệ thống gameplay offline và catalog sáu điểm. Bản thử trên Unity 2022.3 dùng Built-in Render Pipeline, mesh và vật liệu tạo từ mã. Nghiệm thu bản phát hành gồm kiểm tra trực quan và đo frame time trên thiết bị mục tiêu.

## 5. Nội dung và thông số ban đầu

### 5.1 Cần câu và nhân vật

| Cần thường | Cấp mua | Giá xu | Sát thương | Lực kéo | Tầm ném | Hệ số chí mạng |
|---|---:|---:|---:|---:|---:|---:|
| R01 · Cần Tre | 1 | Cấp sẵn | 25 | 25 | 3 | 1,50 |
| R02 · Cần Sông | 5 | 80.000 | 50 | 50 | 5 | 1,55 |
| R03 · Cần Thủy Triều | 10 | 260.000 | 75 | 75 | 7 | 1,60 |
| R04 · Cần Thượng Lưu | 15 | 550.000 | 100 | 100 | 9 | 1,65 |
| R05 · Cần Lá Phong | 20 | 900.000 | 125 | 125 | 12 | 1,70 |
| R06 · Cần Bình Minh | 25 | 1.600.000 | 150 | 150 | 15 | 1,75 |

Hai cần giới hạn sưu tầm dùng chỉ số R04 và R06, lần lượt mở ở cấp 15 và 25, giá 700.000 và 2.000.000 xu. `Giới hạn` là nhóm sưu tầm, ghi rõ Bản sưu tầm trong mô tả, giữ khả dụng cố định trong bản đầu. Không có nâng cấp cấp độ cần trong bản đầu. Tầm ném là chỉ số hạng cần, không phải mét. Sát thương làm giảm sức cá. Lực kéo giúp thu ngắn khoảng cách. Hệ số chí mạng nhân tốc độ giảm sức cá ở lượt đã kích hoạt chí mạng.

| Nhân vật | Điều kiện sở hữu | Lực kéo cấp 1 | Tỷ lệ chí mạng cấp 1 | Kỹ năng chủ động từ cấp 7 | Nội tại từ cấp 15 |
|---|---|---:|---:|---|---|
| Tập Sự | Cấp sẵn | 51 | 0% | Giảm 30 điểm căng | +8 lực kéo |
| Người Dẫn Đò | Cấp hồ sơ 10 và 200.000 xu | 59 | 2% | Giảm 20 điểm căng và thu ngắn 10 điểm khoảng cách | +10 lực kéo |
| Người Giữ Hồ | Cấp hồ sơ 20 và 850.000 xu | 67 | 4% | Giảm 20 điểm căng và 15 điểm sức cá | +4 điểm phần trăm chí mạng |

Mỗi cấp nhân vật sau cấp 1 cộng 3 lực kéo và 0,5 điểm phần trăm chí mạng. Nâng từ cấp nhân vật `n` lên `n+1` giá `15.000 × n²`, với `1 ≤ n < 15`. Kỹ năng chủ động dùng một lần mỗi lượt, chỉ ở pha Kéo. Nếu nâng cấp hoặc đổi đồ khi phiên đang chạy, phiên hiện tại giữ bản trang bị đã chốt.

### 5.2 Cá, phân bố và mức khó

Mỗi ô cá ghi **tên · kg · giá xu · sức cá**. Đây là dữ liệu khởi đầu để đưa vào catalog. Cân nặng cố định theo loài trong bản đầu. Lấy giá từ catalog đang có hiệu lực khi tạo bản xem trước. Mức lực cơ sở lần lượt là A = giá trị cột lực, B = lực + 1, C = lực + 2, D = lực + 4.

| Điểm | Lực A | A · dễ | B · thường | C · khó | D · xa |
|---|---:|---|---|---|---|
| M01 | 4 | Chép Bờ Cỏ · 8 · 16.000 · 50 | Rô Đốm Bạc · 12 · 18.000 · 60 | Trắm Vây Ngọc · 18 · 22.000 · 68 | Trê Mắt Vàng · 25 · 27.000 · 72 |
| M02 | 5 | Mè Dòng Xanh · 58 · 42.000 · 68 | Chép Lam · 84 · 48.000 · 90 | Ngạnh Vân Sông · 120 · 58.000 · 100 | Trắm Vảy Đồng · 180 · 70.000 · 112 |
| M03 | 6 | Kim Cát · 180 · 85.000 · 95 | Nục Vây Lam · 300 · 95.000 · 125 | Mú Vảy San Hô · 620 · 118.000 · 142 | Đuối Đốm Hổ Phách · 980 · 145.000 · 155 |
| M04 | 8 | Lăng Dòng Xiết · 640 · 145.000 · 128 | Tầm Vân Đá · 1.800 · 160.000 · 170 | Trắm Giáp Xám · 5.200 · 195.000 · 190 | Kình Đập Cổ · 10.000 · 240.000 · 215 |
| M05 | 10 | Koi Lá Phong · 5.400 · 245.000 · 165 | Chép Vảy Hổ Phách · 11.800 · 265.000 · 220 | Hồng Vĩ Sương Thu · 22.000 · 320.000 · 245 | Lân Hồ Thu · 50.000 · 390.000 · 270 |
| M06 | 12 | Vược Sương Mai · 48.000 · 390.000 · 205 | Long Ngư Rạng Đông · 82.000 · 425.000 · 280 | Lam Kình Ánh Ngọc · 130.000 · 520.000 · 305 | Huyền Lân Thái Dương · 230.000 · 680.000 · 340 |

- Tầm gần rút A/B/C theo trọng số 50/35/15. Tầm xa rút B/C/D theo trọng số 30/45/25. D chỉ xuất hiện ở xa. M01 cần R02 hoặc tương đương để câu D. Rút loài một lần khi thả và lưu cùng trạng thái ngẫu nhiên. Khôi phục tiếp tục cùng lượt và cùng loài.
- Lần đầu thả tại M01 dùng cá A, chờ cắn 2,5 giây và cửa sổ giật 2,5 giây. Lưu cờ đã bắt đầu hướng dẫn trong giao dịch tạo lượt đầu. Các lượt sau dùng luật thường. Có thể xem lại hướng dẫn ở phần trợ giúp.
- Mục tiêu QA cân bằng gồm mỗi loài A bắt được bằng cần điểm trước và nhân vật cấp 1, mọi loài trong tầm tương ứng bắt được bằng cần gợi ý cùng điểm, ngoại lệ D của M01 dùng R02. Kiểm tra bản đặc tả bằng mô phỏng 20 Hz với người câu cấp 1, không dùng kỹ năng hay chí mạng, giữ đến 82 điểm căng rồi nhả đến 33. Cả 42 tổ hợp theo yêu cầu trên hoàn tất pha kéo trong 7,65–21,55 giây. Playtest trên máy thật sẽ xác định độ khó và tỷ lệ thắng.

## 6. Máy trạng thái và mô phỏng một lượt câu

```mermaid
stateDiagram-v2
  [*] --> Ready
  Ready --> WaitBite: Lưu lượt và trừ thể lực
  WaitBite --> Strike: Cá cắn
  Strike --> Fight: Giật hợp lệ
  WaitBite --> Finalizing: Bỏ lượt hoặc hết hạn
  Strike --> Finalizing: Tuột mồi hoặc bỏ lượt
  Fight --> Finalizing: Lên bờ, đứt dây, hết giờ hoặc bỏ
  Finalizing --> Result: Ghi kết quả vào hồ sơ
  Result --> Ready: Câu tiếp
```

### 6.1 Điều kiện và thứ tự

| Pha | Quy tắc trên thiết bị | Giao diện |
|---|---|---|
| Sẵn sàng | Kiểm tra cấp, tầm, trang bị, thể lực và khả năng lưu. Mỗi hồ sơ có tối đa một lượt chưa chốt. | Chọn tầm, khóa Thả trong lúc lưu. Nếu còn lượt, cho tiếp tục hoặc bỏ lượt đó. |
| Chờ cá | Tạo lượt, chốt thông số và trang bị, rút loài và trừ 6 thể lực trong một giao dịch. Mốc cắn từ 2 đến 5 giây, trừ hướng dẫn. | Phao báo đang chờ. Giật sớm bị bỏ qua. |
| Giật | Cửa sổ 1,5 giây từ tick cá cắn ở lượt thường. Hết cửa sổ thì tuột mồi. Rút chí mạng một lần khi giật hợp lệ và lưu khi chuyển pha. | Báo cá cắn và hiện nút Giật cần. |
| Kéo | Hạn 40 giây từ Giật hợp lệ. Nhận Giữ, Nhả và Kỹ năng ở tick kế tiếp. Căng 100 liên tục 1 giây gây đứt. Thành công khi sức cá và khoảng cách cùng về 0. | Phản hồi thao tác tức thì. Cảnh báo từ 85 qua màu, nét dây và biểu tượng. |
| Chốt | Kiểm tra hết hạn, áp input theo thứ tự nhận, cập nhật mô phỏng, kiểm tra đứt dây rồi kiểm tra thành công. Bỏ lượt hợp lệ trước khi chốt được ghi là bỏ. Ghi kết quả và tài sản nguyên tử. | Nếu lưu lỗi, cho thử lại cùng lượt. Mở lại app đọc kết quả đã lưu. |
| Kết quả | Thắng ghi cá, XP, tổng kg và điểm mới mở cùng kết quả. Thua hoặc bỏ lượt giữ chi phí đã trừ và không cấp tài sản. | Cho xem điểm mới, câu tiếp hoặc về sảnh. |

Hạn tổng của lượt là 60 giây mô phỏng hoạt động. Đồng hồ dừng khi app mất focus hoặc đang chờ người chơi tiếp tục sau khôi phục. Mất mạng không làm dừng lượt. Lỗi tải cảnh trước Thả không tiêu hao thể lực.

### 6.2 Quy tắc mô phỏng

- Mô phỏng C# chạy trên thiết bị ở nhịp 20 Hz và số nguyên theo đơn vị 1/1.000 điểm. Tính delta từ công thức hữu tỉ, làm tròn về 0 ở mỗi tick một lần cho mỗi delta. Giới hạn độ căng 0–100, sức cá 0–sức khởi tạo và khoảng cách 0–giới hạn kéo. Đếm 20 tick liên tiếp ở độ căng 100 để đứt, đặt lại bộ đếm khi xuống dưới 100.
- Khoảng cách khởi đầu theo điểm là 55/58/62/66/70/74. Tầm xa thêm 12 điểm. Khoảng cách tăng tối đa 100. Bắt đầu kéo với căng 20. `P` là tổng lực kéo nhân vật, nội tại và cần. `F` là lực loài cộng dao động theo điểm.
- Khi **Giữ**, mỗi giây giảm khoảng cách theo `max(2, 9 + 0,06 × P − 0,60 × F)`, giảm sức cá theo `sát thương cần ÷ 5 × hệ số chí mạng` (hệ số 1 khi không chí mạng), tăng độ căng theo `12 + F`. Khi **Nhả**, mỗi giây giảm căng 30 và tăng khoảng cách 2 nếu cá còn sức. Sức cá giữ nguyên khi nhả. Lực kéo và độ căng vẫn được tính tới lúc lên bờ. Kỹ năng áp dụng trước delta của tick.
- Mẫu lực dùng thời gian kể từ Giật hợp lệ. M01 dao động 0. M02 lặp 4 giây, cộng 3 trong giây cuối. M03 lặp 5 giây, cộng 5 ở nửa giây cuối. M04 lặp 6 giây, cộng 6 trong 1,5 giây cuối. M05 lặp 6 giây, cộng 4 trong 2 giây đầu và trừ 2 trong 2 giây cuối. M06 cộng 0, 3 hoặc 5 theo sức cá còn trên 70%, từ 35% đến 70%, hoặc dưới 35%. UI báo sắp tăng lực 0,4 giây trước xung định kỳ. Với M06, báo chuyển pha tại ngưỡng sức.
- Tùy chọn âm thanh, rung và giảm chuyển động chỉ đổi cách hiển thị tín hiệu. Khi mất focus, nhả dây, bỏ input chưa xử lý và tạm dừng mô phỏng. Khi quay lại, chờ người chơi bấm Tiếp tục và nhận thao tác giữ mới.

## 7. Unity, dữ liệu và lưu trữ trên thiết bị

### 7.1 Cấu trúc và phân phối nội dung

- Đích phát hành dùng Unity 6 LTS, C#, URP với Universal Renderer 3D, uGUI, TextMesh Pro và Input System. Chốt bản vá và phiên bản package trong repo. `Bootstrap` nạp hồ sơ, catalog, điều hướng và âm thanh. `Lobby` chứa sảnh và màn quản lý. `Fishing` dùng chung mô phỏng và HUD, nạp cảnh, âm thanh và VFX theo cấu hình map.
- Tách luật mô phỏng, tiến trình và kinh tế vào C# thuần. Unity nhận input, hiển thị trạng thái theo tick và gọi lớp lưu trữ. Chạy kiểm thử luật chơi độc lập với scene.
- Biên soạn bằng ScriptableObject, xuất catalog JSON có schema, phiên bản và ID ổn định. Đóng gói đủ asset cho **sáu điểm câu** trong bản cài, gồm hướng dẫn và tiếng Việt. Có thể dùng Addressables với nhóm cục bộ để chia và giải phóng asset theo khu.
- Kiểm tra lúc build gồm đủ sáu map đúng mốc mở, pool và trọng số hợp lệ, có cá ở mỗi tầm, đủ đồ khởi đầu, giá/XP không âm, đủ hình/âm/prefab/khóa dịch và có đường bắt cá theo §5.2.
- Giữ Unity Editor/runtime là phụ thuộc engine của phương án hiện tại. Chốt chấp nhận phụ thuộc này trước khi khóa engine. Dự án giữ code, file nguồn asset, JSON catalog và schema save. Tài khoản trực tuyến, đồng bộ, quảng cáo và phân tích là tích hợp tùy chọn về sau. Nếu phát hành nội dung tải thêm, phân phối qua tên miền do dự án kiểm soát và giữ sáu khu bản đầu chơi được offline.

### 7.2 Dữ liệu chuẩn

| Thực thể | Trường và ràng buộc chính |
|---|---|
| `MapDef` | ID, cấp mở, tham chiếu asset cục bộ, pool gần/xa, yêu cầu tầm, XP, mẫu lực, thể lực và phiên bản catalog. |
| `FishDef`, `GearDef` | ID ổn định, tên, hình, kg, giá, chỉ số hoặc hành vi và điều kiện trang bị. Giữ tương thích ID đang được save tham chiếu. |
| `Profile` | ID cục bộ, schema version, XP, thể lực, mốc hồi, trang bị, tổng kg, cá đã bắt, cờ hướng dẫn/đã xem điểm mới và phiên bản hồ sơ. Cấp suy từ XP. |
| `Inventory`, `Wallet`, `Ledger` | Tồn theo loài, số dư, tổng xu bán cá và lịch sử theo ID nguồn giao dịch. |
| `FishingSession`, `CatchResult` | ID lượt và kết quả, map/tầm, pha, tick, loài, trạng thái ngẫu nhiên, độ căng/sức cá/khoảng cách, bộ đếm căng, trạng thái kỹ năng, cấu hình và trang bị đã chốt, outcome và cờ đã xem. Mỗi hồ sơ có tối đa một lượt chưa chốt. Mỗi lượt có tối đa một kết quả. |
| `Operation` | ID và loại lệnh, dữ liệu đã xác nhận, kết quả ghi và tham chiếu nguồn. Bản xem trước khi bán ghi giá và phiên bản kho để kiểm tra lại. |

Xu, kg, số lượng và tổng tích lũy dùng số nguyên 64-bit, kiểm tra tràn khi cộng/nhân và định dạng theo locale. Giữ phiên bản schema save độc lập với catalog. Lưu đủ thông số của lượt dở để khôi phục sau khi catalog đổi phiên bản.

### 7.3 Giao dịch, phục hồi và thời gian

- **Kho lưu cục bộ.** Dùng một kho có giao dịch cho hồ sơ, lượt câu, kho và ví. SQLite là phương án đề xuất. Chốt binding sau khi thử build Android/iOS. Tạo bản sao nhất quán và xác minh khả năng phục hồi. Lưu cài đặt âm thanh, đồ họa riêng trên thiết bị.
- **Thao tác kinh tế.** Thả lưu ID, phí và trạng thái đầu cùng lúc. Chốt lượt ghi kết quả, cá, XP, tổng kg và tiến trình trong một giao dịch. Bán ghi trừ cá, cộng xu và lịch sử cùng lúc. Mua/nâng cấp kiểm tra điều kiện rồi ghi số dư và trang bị nguyên tử. Khóa nút khi ghi. Thử lại cùng ID trả kết quả đã ghi nếu giao dịch đã commit. Nội dung khác dùng cùng ID bị từ chối.
- **Checkpoint.** Lưu ở lúc thả, chuyển pha, dùng kỹ năng, tối thiểu mỗi giây mô phỏng trong pha Kéo và lúc app vào nền nếu hệ điều hành cho phép ghi. Chỉ xác nhận chuyển pha và kỹ năng sau khi lưu. Nếu app bị đóng đột ngột, nạp checkpoint hợp lệ gần nhất, giữ loài và thông số đã chốt, đưa dây về trạng thái Nhả và chờ người chơi bấm Tiếp tục. Nếu kết quả đã lưu, đọc kết quả đó. Khi ghi lỗi tạm thời, dừng mô phỏng và cho thử lại trước khi nhận thao tác tiếp.
- **Hồi thể lực.** Trong lúc app hoạt động, cộng thời gian đơn điệu vào mốc UTC hiệu lực. Lưu mốc và phần hồi lẻ khi ghi giao dịch, vào nền hoặc lưu checkpoint. Khi mở hoặc trở lại, lấy phần thời gian dương giữa UTC thiết bị và mốc hiệu lực đã lưu. Dùng phần thời gian này để hồi đến tối đa 102, rồi đặt mốc mới bằng giá trị lớn hơn giữa mốc đã lưu và UTC thiết bị, kể cả khi đã đầy. Ghi mốc và thể lực cùng giao dịch để một khoảng thời gian chỉ cấp một lần. Sau đó bắt đầu đo thời gian đơn điệu từ mốc mới. Đổi giờ hệ thống không ảnh hưởng thời hạn Giật/Kéo. Thời gian hồi khi đóng app dựa vào đồng hồ thiết bị và chỉ dùng cho tiến trình cá nhân.
- **Migration và phục hồi.** Trước khi nâng schema, tạo bản sao hợp lệ, chuyển đổi trong giao dịch và kiểm tra dữ liệu sau chuyển đổi. Khi thiếu dung lượng, báo lỗi, giữ giao dịch ở trạng thái có thể thử lại. Khi save hỏng, giữ tệp cũ, cho thử đọc lại hoặc xác nhận dùng bản sao đã kiểm tra. Hiện thời điểm bản sao để người chơi biết phần tiến trình có thể mất.

## 8. Tính nhất quán và mở rộng

| Nguy cơ | Yêu cầu xử lý |
|---|---|
| Bấm lặp hoặc đóng app trong lúc ghi | Tuần tự hóa lệnh ghi, kiểm tra phiên bản hồ sơ và dùng ID cố định cho thao tác. Mỗi nguồn cấp cá, XP hoặc xu có ràng buộc duy nhất. |
| Save hỏng hoặc thiếu dung lượng | Kiểm tra schema, dữ liệu và bản sao. UI cho thử lại hoặc xác nhận phục hồi. |
| Catalog đổi khi nâng phiên bản app | Giữ ID ổn định, kiểm tra migration và giữ thông số đã chốt của lượt đang dở. |
| Thay đổi đồng hồ thiết bị | Loại thời gian âm, giữ thể lực trong giới hạn và chỉ ghi mỗi khoảng hồi một lần. |
| Sửa dữ liệu cục bộ | Kiểm tra tính hợp lệ và nhất quán nhằm phát hiện save lỗi. Nếu sau này có tính năng cạnh tranh có thưởng, dùng phiên đủ điều kiện do máy chủ xác thực theo đặc tả riêng. |

Bất biến gồm một phí thả trên mỗi lượt đã lưu, tối đa một kết quả và một lần cấp cá/XP mỗi lượt, tối đa một lần ghi xu mỗi giao dịch bán, kho và số dư không âm. Dùng ID lượt, ID giao dịch và phiên bản catalog khi ghi nhận lỗi.

## 9. Hiệu năng

| Chỉ tiêu | Mục tiêu nghiệm thu |
|---|---|
| Frame time | P95 ≤33,3 ms ở 30 fps trên Android cấu hình thấp và ≤16,7 ms ở 60 fps trên máy tầm trung. Đo cảnh câu, sảnh và kho trong kịch bản chơi 20 phút. |
| RAM | Đỉnh bộ nhớ ≤300 MB trên Android 3 GB. Sau 20 vòng đổi điểm và về sảnh, mức bộ nhớ ổn định tăng ≤20 MB so với vòng 2. |
| Khởi động | P95 ≤6 giây tới sảnh tương tác trên máy thấp, gồm ca cài mới và ca có save ở chế độ máy bay. |
| Vào điểm | P95 ≤3 giây từ Vào điểm đến Thả khả dụng với asset cục bộ. Đo lần đầu và lần vào lại. |
| Ghi giao dịch | P95 ≤500 ms từ xác nhận bán/mua/nâng tới kết quả đã lưu trên máy chuẩn cấu hình thấp. |
| Kích thước tải | Mục tiêu gói đầu ≤100 MB với đủ sáu điểm offline. Xác nhận lại ngân sách trong lát cắt. |

Gộp mesh tĩnh theo vật liệu, bật frustum culling, giới hạn khoảng đổ bóng, nén texture, tái sử dụng VFX và tách canvas tĩnh khỏi HUD. Đo bằng [Unity Profiler](https://docs.unity3d.com/Manual/Profiler.html) trên máy thật rồi xác minh bằng bản release. Chốt nhóm Android thấp/tầm trung và iPhone trước beta. Trong playtest, ghi thời gian tới lần bắt và lần nâng cần đầu, tỷ lệ thắng, lý do thua, số lần hết thể lực, thời gian mở từng điểm và các lỗi lưu/phục hồi.

## 10. Nghiệm thu và kế hoạch phát triển

| Mã | Kịch bản | Kết quả yêu cầu |
|---|---|---|
| QA-01 | Cài mới, bật chế độ máy bay trước lần mở đầu và vào Ao | Tạo hồ sơ và đồ khởi đầu. Thấy đủ sáu điểm đúng thứ tự. Nạp cảnh chưa trừ thể lực. Thả trừ 6 đúng một lần. |
| QA-02 | Chơi ở cấp ngay dưới, bằng và ngay trên 5, 10, 15, 20, 25 | Mỗi điểm khóa/mở đúng. Kiểm tra ở UI và lớp gameplay. |
| QA-03 | Cấp 4 có 150/180 XP, bắt thêm 30 XP. Thử thêm trường hợp vượt nhiều mốc | Mở Bờ Sông Xanh ngay. Ca vượt nhiều mốc hiện đúng thứ tự. Mở lại app giữ tiến trình. |
| QA-04 | Thiếu thể lực, có lượt dở, cần thiếu tầm hoặc cảnh lỗi | Mỗi trạng thái có lý do và đường xử lý. Tầm gần khả dụng khi đủ điều kiện. |
| QA-05 | Hủy nạp, lỗi asset và chuyển map liên tục | Không trừ thể lực trước khi thả. Tác vụ cũ không tự mở cảnh. Giữ vị trí cuộn và giải phóng tài nguyên đúng. |
| QA-06 | Câu đủ 24 loài, thử chí mạng, kỹ năng, hết giờ, đứt và bỏ | Kết quả đúng luật. Cần cùng map bắt được loài tương ứng. Cần điểm trước bắt được cá A ở điểm mới. |
| QA-07 | Tắt/bật mạng khi câu. Đưa app ra nền ở Chờ cá, Giật và Kéo. Buộc đóng trước/sau commit kết quả. | Đổi mạng không ảnh hưởng lượt. Mất focus nhả dây và dừng đồng hồ. Mở lại khôi phục checkpoint hoặc kết quả đã ghi. Không thu phí hay cấp thưởng lần hai. |
| QA-08 | Chạm mua/bán/nâng liên tiếp, đóng giữa giao dịch, dùng bản xem trước cũ và gây đầy bộ nhớ | Giao dịch được ghi trọn vẹn hoặc chưa ghi. Thử lại theo ID không cộng/trừ lần hai. Giá hoặc tồn thay đổi phải xác nhận lại. |
| QA-09 | Kho rỗng, ranh giới nhóm 49/50, 499/500, 4.999/5.000, 49.999/50.000 kg, bán qua bộ lọc và số lớn | Phân nhóm đúng. Nút bán rỗng khóa. Phạm vi bán và tổng xu chính xác, không tràn số. |
| QA-10 | Save cũ, catalog đổi, save hỏng và lỗi migration | Có đường đọc, chuyển hoặc phục hồi rõ ràng. Lượt dở giữ thông số cũ. Lỗi không làm hồ sơ cũ bị ghi đè. |
| QA-11 | Hai hướng ngang, tablet, chữ dài, tắt âm/rung và giảm chuyển động | CTA trong safe area. Cuộn tới thẻ cuối. Tín hiệu cá cắn vẫn nhận biết được. Cài đặt giữ sau mở lại. |
| QA-12 | Câu, bán, nâng cấp và vào từng khu trong chế độ máy bay. Đo tải cảnh và đổi khu | Cả sáu khu chơi được khi đủ cấp. Tiến trình ghi lại chính xác. Đạt ngân sách §9 trên thiết bị chuẩn. |
| QA-13 | Hồi thể lực khi đóng app, đầy thể lực, chỉnh giờ tiến/lùi, đổi múi giờ và mở lặp | Hồi đúng ở ca đồng hồ bình thường. Không vượt 102 hay cấp lặp thời gian vắng. Nhịp Giật/Kéo ổn định. |

1. **Lát cắt nội bộ.** Hoàn thành sảnh, M01–M02, chọn điểm và vòng câu–bán–đổi cần trên thiết bị. Kiểm tra cài mới offline, mở cấp 5, đóng app giữa lượt và giao dịch. Duyệt mẫu sảnh, màn câu và kết quả trên điện thoại thật.
2. **Đủ nội dung bản đầu.** Thêm M03–M06, 24 cá, trang bị, ví và cài đặt. Đóng gói toàn bộ asset bản đầu. Hoàn thiện kiểm tra catalog, migration và sao lưu.
3. **Beta và phát hành.** Playtest từ cấp 1, chỉnh XP/giá/lực và chạy QA-01 đến QA-13 trên Android/iOS. Phát hành sau khi đủ sáu khu chơi được offline và vượt các ca phục hồi tiến trình.
