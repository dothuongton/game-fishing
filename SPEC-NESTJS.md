# Đặc tả Câu Cá Vạn Cân trên NestJS

**Phiên bản 0.6 · 30/11/2026 · Chuyển dịch vụ phòng câu trước, đánh giá tiến trình trực tuyến trong đợt kế tiếp**

NestJS thay máy chủ Python xử lý phòng câu, trạng thái người chơi và chat. Phương án cơ sở giữ Unity 3D và APK làm client, duy trì vòng chơi offline và dùng giao thức hiện tại để APK có thể kết nối. Nếu chọn đưa game lên trình duyệt, dịch vụ NestJS và hợp đồng dữ liệu vẫn dùng lại được. Client web khi đó là một hạng mục riêng cần chọn công nghệ dựng 3D và kiểm tra lại đầu vào cảm ứng.

Bản trình duyệt đã có [spec web v0.8](SPEC-WEB.md), gồm client Three.js, luật câu TypeScript, WebSocket cho phòng local và HTTP cho Vercel hoặc Netlify. Tài liệu v0.6 giữ vai trò đặc tả giao thức APK và các đề xuất về tiến trình trực tuyến.

[Spec 3D v0.5](SPEC.md) là tài liệu tham chiếu mỹ thuật, nội dung và các màn hình. Tài liệu này cập nhật ranh giới client–server, luật mới trong mã nguồn, lộ trình di trú và điều kiện nghiệm thu.

## 1. Hiện trạng và phạm vi di trú

| Lớp | Hiện trạng kiểm tra trong mã | Đích chuyển đổi |
|---|---|---|
| Unity 3D | Sảnh xe chạy, camera, shader, scene, HUD, điều khiển bờ hồ và hiệu ứng nằm trong Unity. | Giữ Unity làm client cơ sở. Sửa kết nối hoặc bộ dựng snapshot khi đổi hợp đồng. |
| Gameplay | `FishingCore.cs` xử lý cấp, rút cá, thả có lực, pha kéo, thể lực, XP, xu, kho, cần và điểm danh. | Chế độ offline giữ C#. Khi duyệt chế độ kinh tế online, chuyển luật có giá trị sang TypeScript và so kết quả bằng cùng tập dữ liệu kiểm thử. |
| Hồ sơ | `OfflineProfileStore.cs` và `AtomicSaveFile.cs` lưu JSON có bản sao. Lượt đang câu có checkpoint cùng hồ sơ. | Tiếp tục đọc hồ sơ offline. Hồ sơ online tương lai có định danh và dữ liệu riêng, nhập có kiểm soát nếu sản phẩm yêu cầu. |
| Phòng thử nghiệm | `server/lake.py` quản lý phòng và slot trong RAM. `server/websocket_gateway.py` chuyển WebSocket qua TCP. `LakeConnection.cs` hiểu TCP theo dòng hoặc WebSocket bảo mật và tự gửi ping. | NestJS xử lý trực tiếp cả TCP và WebSocket với một dịch vụ phòng. Giữ Python làm đường quay lui trong đợt chuyển. |
| Dữ liệu gốc | Sáu hồ, 24 cá, tám cần. Bản hiện tại có một nhân vật có thể nâng cấp, hai cần sưu tầm và mục điểm danh. | Giữ các ID, vị trí và quy tắc đang hoạt động. Khi thêm nhân vật hoặc cơ chế có giá trị, cập nhật catalog có phiên bản và fixture. |

Các khác biệt cần tách rõ khi đọc v0.5 gồm di chuyển dọc bờ, chọn lực ném, điều hướng kéo trái/phải, ba kỹ thuật kéo, phòng hồ 5 người, chat sảnh và điểm danh theo ngày Việt Nam. Mã hiện hành là baseline kiểm thử cho hành vi đã chạy.

| Phương án client | Tận dụng được | Công việc mới |
|---|---|---|
| Unity 3D + NestJS, phương án cơ sở | Scene, vật liệu, camera, animation, âm thanh, màn chơi offline, checkpoint và APK. | Thử tương thích APK, đổi endpoint theo môi trường. Viết client API và giao thức trận mới nếu bật kinh tế online. |
| Web 3D + NestJS | Cùng dịch vụ phòng, catalog, luật TypeScript sau khi port và fixture nghiệm thu. | Chọn giữa Unity Web build hoặc một client WebGL mới. Nhánh WebGL mới cần dựng lại shader, HUD, input touch/audio, nhập model và animation, chiến lược tải cảnh/cached offline. Cần đo riêng Safari iOS và Chrome Android trước khi chọn. |

Với Unity Web, chuyển `LakeConnection` sang lớp cầu nối JavaScript dùng API WebSocket của trình duyệt. TCP theo dòng và các lớp `System.Net` dành cho APK. Kiểm tra cơ chế lưu của trình duyệt, quyền phát nhạc sau thao tác chạm và tải lại tab trước khi cam kết chơi offline trên web. Một spike chạy sảnh và Ao Yên Bình đủ để đo thời gian tải, bộ nhớ, FPS và quyết định có cần client WebGL mới. [Unity Web networking](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-networking.html) · [Unity Web data caching](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.WebGL-dataCaching.html)

## 2. Trải nghiệm và quy tắc cần bảo toàn

- **Sảnh và điều hướng.** Giữ sảnh nhân vật lái xe chở cá trên đường, menu Nhân vật/Cần câu/Kho cá, nút Đi câu cá, ví và bánh răng Cài đặt. Tin nhắn sảnh và phòng hồ là tùy chọn khi có kết nối. Lỗi phòng dẫn về lựa chọn chơi offline mà không làm mất hồ sơ.
- **Tiến trình sáu điểm.** Ao Yên Bình, Bờ Sông Xanh, Bờ Biển Sa Mạc, Đập Thượng Lưu, Hồ Mùa Thu và Hồ Bình Minh mở ở cấp 1/5/10/15/20/25. Kiểm thử dưới mốc, đúng mốc, vượt mốc và quay lại hồ cũ. Cần chỉ giới hạn vùng thả và ảnh hưởng lượt kéo.
- **Đi câu.** Chọn gần/xa, canh lực ném, chờ phao, giật, giữ/nhả và có hướng kéo phản hồi. Giữ tín hiệu đọc được khi tắt âm. Đến bước chuyển luật, lấy trọng số loài, khoảng cách, ngưỡng lực, các cửa sổ kéo và điều kiện kết thúc từ fixture trích xuất từ C#.
- **Kinh tế offline.** Bắt cá tăng kho, XP và tổng kg theo luật hiện hành. Bán cá lấy xu. Điểm danh offline hiện cấp 250 xu mỗi ngày theo giờ Việt Nam. Hồ sơ offline và checkpoint tiếp tục lưu theo bản chụp nguyên tử.
- **Dữ liệu vĩnh viễn.** Hai cần sưu tầm nằm sau sáu chỉ mục cũ trong save. Có fixture save cũ sáu ô cần, fixture mới tám ô và checkpoint ở cả chờ/giật/kéo/thắng/thua. Kiểm tra phục hồi kết quả tránh cấp thưởng lại.
- **Phạm vi phát hành.** Đợt này tập trung phòng thử nghiệm và tương thích APK. Các hệ thống tài khoản, chat công khai và kinh tế có giá trị online được nghiệm thu theo các đợt riêng. Quảng cáo và IAP tiếp tục ngoài phạm vi.

## 3. Đợt 1 · Dịch vụ phòng câu NestJS

### Kiến trúc

```mermaid
flowchart LR
    U["APK Unity 3D"] --> Local["Luật chơi và save offline"]
    U -->|TCP LAN hoặc WSS| T["NestJS · LakeTransport"]
    W["Client web nếu phát triển"] -->|WSS| T
    P["Reverse proxy TLS"] -->|WebSocket /lake| T
    T --> R["LakeRooms · slot, presence, chat"]
    M["Giám sát"] --> H["HTTP /health"]
```

Dùng NestJS 11 với Express từ cấu hình repo, TypeScript strict, Node.js 22 theo `engines`. `LakeRooms` là provider duy nhất giữ trạng thái phòng trong tiến trình. Transport dùng Node TCP và thư viện `ws` để nhận nguyên các bản tin JSON mà `ClientWebSocket` của Unity đang gửi. Các controller REST về sau có thể dùng DTO và `ValidationPipe`. Giao thức phòng hiện kiểm tra kiểu và biên ngay khi phân tích bản tin. [NestJS First steps](https://docs.nestjs.com/first-steps) · [NestJS WebSocket adapters](https://docs.nestjs.com/websockets/adapter) · [ws](https://github.com/websockets/ws) · [NestJS Validation](https://docs.nestjs.com/techniques/validation) · [Node.js LTS](https://nodejs.org/en/about/previous-releases)

| Thành phần | Hành vi |
|---|---|
| HTTP | `GET /health` trả 200 và chuỗi `Van Can online`. Endpoint dùng kiểm tra tiến trình đang phục vụ. |
| WSS | Đường dẫn `/lake`, một tài liệu JSON mỗi bản tin UTF-8. Proxy cấp TLS. TCP có thể tắt ở môi trường Internet. |
| TCP | Cổng mặc định 8765, mỗi tài liệu JSON kết thúc bằng dòng mới. Dùng loopback hoặc mạng riêng. |
| Phòng | `map = -1` là chat sảnh, tối đa 40 slot. `map = 0..5` là hồ, mỗi hồ tối đa 5 slot. Cấp slot trống nhỏ nhất, giải phóng khi ngắt. Slot chỉ là vị trí tạm. |
| Độ bền | TTL trước khi join 8 giây, rỗi sau join 30 giây. Ping từ APK cập nhật TTL. Phòng và tin nhắn trong RAM mất khi khởi động lại, client tham gia lại từ màn hình phòng. |

### Hợp đồng tương thích

| Hướng | Bản tin | Quy tắc |
|---|---|---|
| Client → server | `{"kind":"join","map":0}` | Gửi đầu phiên kết nối. Server xác định phòng theo chỉ mục trên. |
| Server → client | `{"kind":"joined","slot":0}` | ACK trước ảnh chụp presence. |
| Server → client | `{"kind":"presence","peers":[{"slot":0,"state":0}]}` | Broadcast trong cùng phòng khi vào, rời hoặc thay đổi state thật. |
| Client → server | `{"kind":"state","state":2,"positioned":true,"bank":125,"depth":-40}` | Áp dụng trong phòng hồ. State 0–3. Vị trí là số nguyên bank 66–195 và depth −450–1000. Server dùng slot gán từ kết nối. Sai trường vị trí thì chỉ giữ state. |
| Client ↔ server | `{"kind":"chat","text":"Xin chào"}` | Server chuẩn hóa khoảng trắng, tối đa 160 ký tự và 1 tin/giây mỗi kết nối. Khi phát trả về slot người gửi. |
| Client → server | `{"kind":"ping"}` | Giữ kết nối. |
| Server → client | `{"kind":"error","text":"Phòng đã đủ chỗ."}` | Gửi trước khi đóng kết nối khi phòng đầy. |

Giới hạn bản tin inbound 2.047 byte. Giao thức đợt đầu giữ mã định danh kiểu `kind` và schema của APK. Định danh có tài khoản và hợp đồng version hóa cần endpoint riêng để tránh đổi ngầm giao thức cũ. Phòng hiện dùng để đồng bộ người và chat. XP, thể lực, kho và ví vẫn do luật offline quản lý.

## 4. Đợt 2 · Nền tảng tiến trình online nếu được duyệt

Chỉ tiến hành sau khi có kịch bản sản phẩm cần đồng bộ nhiều thiết bị hoặc kinh tế server. Kiến trúc đề xuất là một ứng dụng NestJS theo module, một PostgreSQL, cùng catalog dùng cho client và server. Redis phù hợp khi đã cần chia tải phòng qua nhiều instance. Bắt đầu với một instance, đo mức tải và giữ giao dịch kinh tế trong PostgreSQL. [NestJS Databases](https://docs.nestjs.com/techniques/database) · [NestJS Authentication](https://docs.nestjs.com/security/authentication)

| Module | Trách nhiệm |
|---|---|
| Auth và Profiles | Định danh, quyền trên hồ sơ, phiên đăng nhập, hồ sơ mới, snapshot có revision. |
| Catalog | ID bền vững, `catalogVersion`, bảng hồ–cá–cần, dữ liệu giá và mốc cấp. Giữ phiên bản của lượt dở khi publish catalog mới. |
| Fishing | Một lượt chưa chốt mỗi hồ sơ online, phase machine, tick, RNG, trang bị cố định theo lượt và checkpoint. |
| Economy | Ví, kho, mua/trang bị cần, nâng cấp, bán và điểm danh. Ghi thay đổi và ledger cùng giao dịch. |
| Social | Phòng, kết nối lại, chat, chặn/quản trị khi phát hành công khai. |
| Ops | Health/readiness, số đo tải, log có correlation ID, sao lưu và khôi phục. |

### Hợp đồng dự kiến

| Luồng | API dự kiến | Kết quả chuẩn |
|---|---|---|
| Nạp game | `GET /v1/profile`, `GET /v1/catalog` | Trả hồ sơ, revision, phiên bản catalog và thời gian server. |
| Thả và truy vấn | `POST /v1/rounds`, `GET /v1/rounds/{id}`, `POST /v1/rounds/{id}/abandon` | Khởi tạo khi tải cảnh xong. Kiểm tra sở hữu, mốc cấp, tầm và thể lực. Lưu chi phí cùng lượt đúng một lần. |
| Điều khiển | Kênh `/v1/gameplay` | Gửi hành động giật, giữ, nhả, đổi hướng và kỹ năng theo `sessionId`, `sequence` và phiên điều khiển. Server trả tick và snapshot. |
| Giao dịch | `POST /v1/sales/quote`, `POST /v1/sales/confirm`, `POST /v1/gear/purchase`, `/equip`, `/upgrade` | Báo giá có revision và thời hạn. Xác nhận ghi cùng ledger. Mua và trang bị là hai lệnh riêng. |
| Điểm danh | `POST /v1/check-ins` | Ngày tính từ thời gian server theo `Asia/Ho_Chi_Minh` và duy nhất theo hồ sơ + ngày. |

Các POST tạo giá trị nhận khóa idempotency. Khóa dùng lại với cùng lệnh trả kết quả đã ghi. Nội dung khác cùng khóa bị từ chối. Bất biến cần ràng buộc ở cơ sở dữ liệu gồm một lượt hoạt động, một lần cấp cho một nguồn, số dư/tồn không âm và chi phí trùng bằng 0. Trả xu, tổng kg và tổng số lớn dưới dạng chuỗi thập phân ở JSON, xử lý `bigint` trong domain. Tiến trình trực tuyến đọc từ bản ghi server. Client chỉ gửi hành động và nhận kết quả.

### Port luật câu có kiểm chứng

1. Tách fixture từ `FishingCore.cs` và `tests/FishingCoreSmoke.cs`. Cố định chuỗi lần rút RNG trong kiểm thử. Kiểm tra bảng loài, ngưỡng mốc, kết quả kéo đúng/sai, kỹ thuật, XP và giới hạn thể lực.
2. Tách state reducer TypeScript thuần, nhịp 20 Hz và số nguyên tỉ lệ 1/1.000 như baseline. So theo chuỗi tick giữa C# và TypeScript. Chú ý cách chia số nguyên, miền giá trị và thứ tự tính thắng/thua. Tính năng ném theo nhịp cần đồng hồ và điều kiện dung sai do server định nghĩa.
3. Khi server thực sự điều khiển lượt, pin snapshot trang bị/RNG/catalog lúc thả. Client nội suy hình, hiệu ứng và UI. Lưu checkpoint đủ để khởi động lại và chốt kết quả đúng một lần. Điều kiện timeout, reconnect, mất focus và phản ứng với mạng cần playtest riêng vì đồng hồ online khác UX offline.
4. Giữ hồi thể lực offline theo mốc đang dùng cho save. Ở online chuyển sang thời gian server, kiểm tra biên đầy/thừa và đổi ngày Việt Nam. Đo tác động độ trễ lên thao tác giật trước khi bật mặc định.

### Hồ sơ cũ và bảo vệ kinh tế

Phương án mặc định giữ tiến trình offline tách khỏi hồ sơ có giá trị online. Nếu cần nhập save, thiết kế bước lấy đồng ý của người chơi, xem trước, kiểm tra schema và ánh xạ ID theo catalog. Dùng bản sao sẵn có và fixture save phiên bản cũ. Quyền lợi nhập cần chính sách sản phẩm vì file ngoại tuyến do máy khách kiểm soát. Một hồ sơ online chỉ được nhập một lần, có nhật ký nguồn. Giữ lượt offline dở chạy trong chế độ offline, kết thúc trước khi đổi mode.

Ở môi trường công khai bổ sung xác thực, kiểm tra quyền sở hữu theo đối tượng, giới hạn theo IP/tài khoản, kiểm soát origin cho web, giám sát kết nối và quy tắc kiểm duyệt chat. Đồng bộ số xu và cá phải được chốt bởi server. Giữ secret trong môi trường và hạn chế dữ liệu cá nhân xuất hiện trong log.

## 5. Nghiệm thu và chuyển vận hành

| Cổng | Điều kiện đạt |
|---|---|
| CI | `npm ci`, `npm test` và `./scripts/test-core.sh` đạt. Kiểm tra lockfile và Node LTS đúng nhánh. |
| Phòng | TCP và WS nối cùng phòng, thấy cùng presence và chat. Phòng 5 người báo đầy ở thành viên thứ 6. Không phát chat sang phòng khác. Ngắt rồi vào lại lấy slot trống. |
| Giao thức | Bản tin quá giới hạn, kiểu hoặc đường dẫn sai bị từ chối. TTL dọn slot, kết nối mới không thừa state. Reverse proxy giữ frame qua WSS và phục vụ health. |
| APK | Hai thiết bị dùng APK sẵn có thử phòng nối LAN/WSS, vào hồ, di chuyển, chat, rời và kết nối lại. Xác minh chơi offline, load save và lên cấp khi server tắt. |
| Nền tảng online | Chạy replay C#/TS, tranh chấp cùng hồ sơ từ hai máy, retry sau commit, crash giữa checkpoint và chốt, ranh giới điểm danh, quota và tải phòng. |
| Hiệu năng | Đo trên thiết bị và máy chủ staging. Đề xuất ban đầu dùng 30 phiên cùng lúc, 5 người/phòng, RTT mục tiêu 100 ms. Đo P95 độ trễ presence, CPU/bộ nhớ và event loop lag trước khi tăng tải. |

Triển khai thử trên endpoint staging. So protocol với Python và chạy smoke trên Unity/Android. Khi đạt, cấu hình reverse proxy trỏ dịch vụ NestJS. Giữ endpoint và rollback sang Python nếu tỷ lệ kết nối lỗi tăng. Mỗi lần rollback hoặc restart làm mới slot. Hồ sơ offline nằm trên thiết bị nên thích hợp kiểm tra trước/sau khi chuyển endpoint.

Chỉ bàn giao nhánh web 3D sau quyết định triển khai client và nghiệm thu sảnh, chọn hồ, một lượt câu, kho và phục hồi save trên trình duyệt mục tiêu.
