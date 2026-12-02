# Đặc tả Câu Cá Vạn Cân trên web 3D

**Phiên bản 0.8 · 01/12/2026**

Câu Cá Vạn Cân là game trình duyệt TypeScript. Người chơi đặt tên, chọn ảnh đại diện, vào sảnh, đi câu ở sáu địa điểm, bán cá để mua cần và phát triển tay câu. Sảnh có nhân vật lái xe chở cá lớn. Màn câu là cảnh 3D chạy theo từng khung hình. Phòng trực tuyến chia sẻ người chơi, vị trí và tin nhắn. Tiến trình câu cá nhân lưu trên thiết bị.

## 1. Đối chiếu thiết kế và hiện trạng

| Nguồn | Giữ lại | Điều chỉnh cho web |
|---|---|---|
| [Spec Unity v0.5](SPEC.md) và các ảnh mẫu ban đầu | Sảnh xe chạy, sáu địa điểm, các mốc cấp, kho cá, cần, nhân vật, ví, cài đặt góc trên phải. Cảnh và tài sản mang chủ đề câu cá Việt Nam. | Bản web hiện hành có một tay câu với sáu ảnh đại diện. Danh sách nhiều nhân vật có model và chỉ số riêng thuộc đợt mở rộng nội dung. |
| [Spec NestJS v0.6](SPEC-NESTJS.md) | Ranh giới giữa hồ sơ cá nhân và phòng trực tuyến. Giao thức APK có máy chủ riêng. | Phiên web dùng hợp đồng HTTP hoặc WebSocket tương ứng môi trường. Tên hiển thị và ảnh đại diện gửi cùng phiên phòng. |
| Bản web v0.7 và ảnh Ao Yên Bình lúc 01:15 ngày 01/12/2026 | Canvas có tay câu, cần, dây và mặt nước. Vùng gần/xa và canh lực ném vẫn có vai trò trong gameplay. | Hai thanh vị trí chuyển thành cần điều hướng và phím. Cụm Quăng/Thu, kỹ năng và bộ bổ trợ chiếm các vị trí cố định. Ao Yên Bình có thêm lớp chi tiết ven bờ, mặt nước và hiệu ứng theo pha. |
| Danh mục hiện có | 24 loài, 8 cần, mốc mở hồ, lọc trọng lượng và bán cá nhiều số lượng. | Dùng hình minh họa lớn, tách nhãn sở hữu khỏi nút mua, hiện giá và cấp yêu cầu ngay trên thẻ. |

Nguồn dữ liệu chạy cho cân bằng và bán cá là [web/src/game.ts](web/src/game.ts). Những yêu cầu về model rig, tải tài sản theo khu vực và kinh tế trực tuyến ở các mục sau là các đợt phát triển tiếp theo.

## 2. Hồ sơ, sảnh và tiến trình bản đồ

1. Lần đầu vào, hộp tạo hồ sơ yêu cầu **tên hiển thị** và cho chọn một trong sáu ảnh đại diện. Mặc định chọn Nón lá. Chỉ khi tên hợp lệ mới vào sảnh.
2. Tên chuẩn hóa Unicode NFC, bỏ khoảng trắng ở hai đầu, gộp khoảng trắng liên tiếp. Tên có 3–24 ký tự Unicode, bắt đầu bằng chữ hoặc số. Các ký tự còn lại gồm chữ, dấu, số, khoảng trắng, dấu gạch dưới, chấm, nháy đơn và gạch ngang.
3. Tên và ảnh đại diện xuất hiện ở sảnh, màn câu và trong phòng đang tham gia. Mở **Cài đặt → Hồ sơ người chơi** để đổi. Cài đặt lưu theo trình duyệt cùng tên miền. Tên hiển thị có thể trùng vì người chơi hiện dùng phiên phòng tạm thời.
4. Sảnh giữ hồ sơ và XP bên trái, nhân vật, cửa hàng và kho bên dưới. Thể lực, ví, tin nhắn và biểu tượng cài đặt nằm bên phải phía trên. **Đi câu cá** mở lưới điểm câu. Hồ đã khóa hiện cấp cần đạt. Hồ đã mở vẫn truy cập được sau khi người chơi lên cấp.
5. Trên màn chuẩn bị, xem tầm cần và chọn vùng gần/xa. Cần phải đạt tầm tối thiểu để chọn vùng xa. Người chơi có thể vào phòng trực tuyến hoặc bắt đầu câu cá nhân ngay.

| Điểm câu | Cấp hồ sơ mở | XP khi bắt thành công | Tầm cần tối thiểu để thả xa |
|---|---:|---:|---:|
| Ao Yên Bình | 1 | 30 | 4 |
| Bờ Sông Xanh | 5 | 75 | 5 |
| Bờ Biển Sa Mạc | 10 | 120 | 7 |
| Đập Thượng Lưu | 15 | 160 | 9 |
| Hồ Mùa Thu | 20 | 200 | 12 |
| Hồ Bình Minh | 25 | 250 | 15 |

Cấp hồ sơ tối đa 30. Một lần quăng thành công tiêu 6 thể lực. Thể lực có tối đa 102 và hồi 1 điểm mỗi 3 phút. Điểm danh nhận 250 xu mỗi ngày theo giờ Việt Nam. Ném chuẩn và vùng xa tác động tới khoảng cách và phân bố loài sau phần hướng dẫn.

## 3. Màn câu và điều khiển

Màn câu ưu tiên khung ngang trên điện thoại. Cảnh 3D dẫn mắt từ tay câu ở bờ gần qua dây và phao đến mặt nước. Mỗi điểm có màu nước, bờ và nền riêng. Sảnh giữ cảnh xe chở cá. Độ sáng và đường viền giúp nhận ra phao, dây, nút và biểu tượng trên cả cảnh sáng lẫn cảnh tối. Khi cá cắn hoặc dây căng, cảnh phản hồi tại vị trí phao và dây, đồng thời HUD hiện chữ tương ứng.

```text
┌─────────────────────────────────────────────────────────────────────────┐
│ ‹ Tên điểm câu                     Thể lực · Xu · Chat · Cài đặt        │
│                                                  Ảnh đại diện · Tên     │
│                                                                         │
│               Bờ, tay câu, dây, phao và mặt nước                        │
│                                                                         │
│                      Chỉ dẫn theo pha                       ○  ○        │
│                                                        ○          ○     │
│        ◉           Chỉ số khi đang kéo            ○ Bổ trợ   ◯ Cần      │
│   Điều hướng                                               Quăng/Thu   │
└─────────────────────────────────────────────────────────────────────────┘
```

- **Góc dưới trái** đặt cần điều hướng tròn. Trước khi quăng, kéo cần để đi dọc bờ hoặc tiến/lùi trong dải đất cho phép. Khi đang kéo cá, gạt trái/phải để đổi hướng. Máy tính dùng WASD hoặc phím mũi tên. Thả tay, hủy thao tác hoặc mất focus sẽ đưa cần về tâm.
- **Góc dưới phải** có một nút tròn chính ở vị trí cố định. Nút chuyển biểu tượng, màu và nhãn từ **Quăng cần** sang **Thu cần** theo pha. Các kỹ năng nhỏ hơn xếp thành cung quanh nút chính. **Giật cần** xuất hiện riêng khi cá cắn. Bộ bổ trợ nằm cạnh cung kỹ năng và mở màn trang bị trước khi quăng.
- **Giữa phía dưới** hiện chỉ dẫn ngắn theo pha. Khi canh lực, hiện thanh lực ném. Khi kéo, hiện độ căng, sức cá, khoảng cách và thời gian còn lại. Giữ phần giữa của cảnh thông thoáng để theo dõi cá, phao và dây.
- **Cảm ứng và bàn phím.** Giữ **Thu cần** bằng một ngón vẫn đổi hướng hoặc bấm kỹ năng được bằng ngón khác. Vùng chạm của mỗi điều khiển tối thiểu 44 × 44 CSS px và nằm trong vùng an toàn. Khi màn hẹp, thu gọn nhãn và cung kỹ năng để các vùng chạm vẫn tách nhau. Phím Space tương ứng thao tác chính theo pha. Phím 1–5 dùng kỹ năng.

| Pha | Nút chính | Thao tác liên quan | Phản hồi giữa màn |
|---|---|---|---|
| Sẵn sàng | **Quăng cần**. Bấm để canh lực. Bấm lần nữa để chốt và quăng. | Cần điều hướng di chuyển tay câu. | Hiện tầm đang chọn, chi phí thể lực và thanh canh lực khi bắt đầu canh. |
| Chờ cá | **Thu cần**. Bấm để kết thúc lượt. | Giữ chi phí 6 thể lực đã trừ. | Chỉ dẫn chờ, phao và vòng nước. |
| Cá cắn | **Thu cần** vẫn kết thúc được lượt. | Bấm nút riêng **Giật cần** hoặc Space để móc cá. | Tín hiệu chữ và hình tại phao. Âm thanh và rung hỗ trợ khi bật. |
| Đang kéo | Giữ **Thu cần** để kéo. Nhả để giảm căng. | Space giữ/nhả tương ứng. Gạt trái/phải khi được báo đổi hướng. | Hiện độ căng, sức cá, khoảng cách và đồng hồ. Kỹ năng đã mở dùng một lần mỗi lượt. Kéo sai hướng tăng căng dây. |
| Kết quả | **Câu tiếp** trở về trạng thái sẵn sàng ở cùng điểm. Lượt mới bắt đầu khi quăng. | Có thể đổi điểm hoặc về sảnh. | Hiện loài, cân nặng và XP nếu bắt được cá. Khi thua, hiện lý do như cá thoát, hết giờ, đứt dây hoặc đã thu cần. |

Luật câu chạy 20 Hz. Kết quả thắng ghi cá, XP và tổng kg cùng checkpoint. Khi tab ra nền, lượt tạm dừng và dây chuyển về trạng thái nhả. Khi quay lại, người chơi xác nhận tiếp tục để khôi phục loài, trang bị, kỹ năng, bổ trợ và trạng thái đã lưu.

## 4. Nhân vật, kỹ năng, bổ trợ và vật phẩm

### Nâng sức câu

Cấp nhân vật tối đa 15 và độc lập cấp hồ sơ. Cấp nhân vật tăng lực kéo và chí mạng, đồng thời mở mốc của kỹ năng và bổ trợ. **Nhân vật → Kỹ năng/Bổ trợ** hiện hạng hiện tại, điều kiện cấp, hiệu ứng hiện tại và hiệu ứng hạng kế. Nâng hạng trừ xu cùng giao dịch lưu. Người chơi trang bị một bộ bổ trợ cho lượt sau. Hồ sơ v0.7 và hồ sơ nhập từ Unity bắt đầu với hạng cơ bản.

| Kỹ năng | Hạng 1 | Hạng 2 | Hạng 3 |
|---|---|---|---|
| Giật mạnh | Cấp 1, giảm 12,5% sức tối đa của cá | Cấp 3, 8.000 xu, 15% | Cấp 9, 30.000 xu, 18% |
| Hãm cá | Cấp 1, giảm một nửa lực cá trong 3 giây | Cấp 4, 10.000 xu, 3,8 giây | Cấp 10, 36.000 xu, 4,6 giây |
| Xả cước | Cấp 1, giảm 35 điểm căng | Cấp 5, 12.000 xu, 42 điểm | Cấp 11, 42.000 xu, 50 điểm |
| Giữ dây | Cấp 7, giảm 30 điểm căng ở lần kích hoạt tiếp theo | Cấp 8, 16.000 xu, 36 điểm | Cấp 14, 48.000 xu, 44 điểm |
| Kéo dứt điểm | Cấp 12, giảm 12% sức cá còn lại và 8 điểm căng | Cấp 13, 80.000 xu, giảm 16% và 12 điểm | Cấp 15, 160.000 xu, giảm 20% và 16 điểm |

Ba kỹ thuật ở cấp 1 có sẵn để giữ cân bằng của Ao Yên Bình. Các nút khóa hiện điều kiện và các nút đã dùng hiện trạng thái theo lượt. Phím 1–5 tương ứng thứ tự trong bảng.

| Bộ bổ trợ | Hạng 1 | Hạng 2 | Hạng 3 |
|---|---|---|---|
| Bộ cơ bản | Có từ cấp 1, chỉ số mặc định | — | — |
| Bộ trợ lực | Mở cấp 4, tăng 8% sát thương khi giữ kéo | Cấp 8, 20.000 xu, +13% | Cấp 13, 70.000 xu, +19% |
| Bộ chống căng | Mở cấp 7, giảm 8% tốc độ căng dây khi giữ kéo | Cấp 10, 30.000 xu, −14% | Cấp 15, 100.000 xu, −20% |

### Cửa hàng, cần câu và cá

**Sảnh → Cửa hàng** gom bốn danh mục **Cần câu**, **Nhân vật**, **Kỹ năng** và **Bổ trợ**. Các giao dịch dùng xu từ hồ sơ. Cần mua xong chuyển sang **Đã mua**, sau đó có thể chọn **Trang bị**. Hạng kỹ năng và bổ trợ hiện giá, mốc cấp nhân vật và hiệu ứng tiếp theo. Kho cá vẫn là nơi xem bộ sưu tập và bán cá.

- Thẻ cần có hình, tên, nhóm thường hoặc sưu tầm, và một nhãn **Đã khóa**, **Đã mở khóa**, **Đã mua** hoặc **Đang trang bị**. Nút mua và nút trang bị là hành động riêng. Cần khóa hiện cấp thiếu. Cần đã mở khóa hiện giá, tầm, lực kéo và sức làm cá mệt.
- Thẻ cá đã khám phá có ảnh minh họa, tên, cân nặng, giá và số lượng. **Đã khám phá** áp dụng cho loài đã bắt, kể cả sau khi bán hết. Loài khóa có ảnh bóng và nhãn **Chưa khám phá**. Bán cá hoặc bán hết kho đều yêu cầu số lượng hợp lệ và ghi ví cùng hồ sơ.
- Ở đợt tài sản hoàn chỉnh, mỗi cần có dáng thân và bộ cuộn nhận ra được. Mỗi họ cá có hình thân, vây và màu riêng. Thumbnail tạo từ asset 3D cùng chiều ánh sáng. Cảnh 3D chi tiết chỉ nạp khi người chơi mở mục xem gần.

## 5. Đồ họa, animation và thư viện TypeScript

Mục tiêu là 3D cách điệu có chất liệu. Nhân vật có dáng rõ ở cỡ màn hình chơi, nét mặt đọc được khi xem gần, trang phục và phụ kiện miền sông nước. Ao Yên Bình dùng lớp bờ gần, mặt nước, bờ xa và đồi/sương để tạo chiều sâu. Các hồ còn lại vẫn khác nhau về thời gian, màu, địa hình và nhịp cá. Ưu tiên khả năng đọc phao, dây câu và nút trước các lớp hiệu ứng.

| Công cụ | Quyết định | Vai trò |
|---|---|---|
| Three.js, TypeScript, Vite | Tiếp tục dùng stack hiện tại. | Một renderer WebGL cho cảnh. Giữ DOM/CSS cho text, gamepad cảm ứng và thao tác trợ năng. |
| Three.js GLTFLoader, AnimationMixer | Bổ sung khi có nhân vật rig và bộ GLB đầu tiên. | Nạp mô hình, chất liệu PBR, animation blend. Bộ clip tối thiểu gồm idle, walk, ride, cast, wait, strike, reel, recover, celebrate; gắn cần vào xương hoặc socket tay. |
| Blender và glTF Transform, Meshopt, KTX2 | Pipeline dựng và nén asset. glTF Transform chạy khi chuẩn bị nội dung. | Xuất GLB, tối ưu mesh và animation bằng Meshopt, WebP cho thumbnail, KTX2/Basis cho texture 3D nếu phép đo VRAM và thời gian nạp phù hợp. |
| Three.js EffectComposer | Thử trên cấu hình cao khi có cảnh mẫu. | Bloom chọn lọc cho highlight và phản hồi cá hiếm. Cấu hình thấp dùng vật liệu đơn giản, bóng gọn và hạt nhỏ. |
| `ws` với NestJS | Dùng ngay trên máy chủ phòng riêng. | Đẩy tên, avatar, vị trí và chat. Mô phỏng cá nhân chạy ở TypeScript phía client. |
| Colyseus | Đánh giá ở đợt có gameplay do máy chủ quyết định hoặc phòng lớn hơn. | Đồng bộ patch theo schema và quản lý vòng đời phòng. Cần đo thêm chi phí di trú giao thức và vận hành trước khi thêm dependency. |
| Playwright | Chọn làm công cụ QA cho luồng trình duyệt và hai phiên chơi. | Emulate mobile, kiểm mất mạng, khác phiên lưu, tên Unicode và onboarding. Đo GPU, rung và cảm ứng trên máy thật. |

Giữ Three.js trực tiếp vì dự án đã có renderer và UI DOM. React Three Fiber là renderer cho React, phù hợp nếu dự án tự chọn chuyển UI/scene sang React ở một đợt riêng. Thay engine hay renderer cấp cao ở đợt này sẽ làm tăng phạm vi di trú mà vẫn cần cùng công việc dựng model, chất liệu và animation. [Three.js GLTFLoader](https://threejs.org/docs/pages/GLTFLoader.html) · [AnimationMixer](https://threejs.org/docs/pages/AnimationMixer.html) · [EffectComposer](https://threejs.org/docs/pages/EffectComposer.html) · [KTX2Loader](https://threejs.org/docs/pages/KTX2Loader.html) · [glTF Transform](https://gltf-transform.dev/) · [React Three Fiber](https://r3f.docs.pmnd.rs/getting-started/introduction) · [Colyseus State Synchronization](https://docs.colyseus.io/state) · [Playwright Emulation](https://playwright.dev/docs/emulation)

### Hai bước nâng hình ảnh

1. **Cảnh chạy hiện tại.** Cải thiện Ao Yên Bình bằng bờ nhiều lớp, cây và thủy thực vật, vật liệu nước có phản sáng theo góc nhìn, hiệu ứng quăng, cá cắn và kéo. Dựng biến thể pose tay câu và chuyển động phù hợp với pha. Dùng hạt tái sử dụng và giới hạn mật độ điểm ảnh ≤ 1,5.
2. **Bộ tài sản phát hành.** Làm một tay câu rig hoàn chỉnh, xe và cá lớn cho sảnh, cần Tre, cá Chép Bờ Cỏ và Ao Yên Bình làm chuẩn. Sau khi duyệt, mở rộng catalogue. Với từng GLB lưu phiên bản, tác giả/quyền sử dụng, số tam giác, số vật liệu, kích thước nén, tên clip và ảnh tham chiếu. Đo trước khi bật hiệu ứng hậu kỳ hay tăng mật độ bề mặt.

Ngân sách nghiệm thu đề xuất trên thiết bị 30 FPS là p95 thời gian khung hình ≤ 33 ms khi câu, với tương tác hiển thị trong khung hình sau. Bản điện thoại tắt hiệu ứng nặng, giới hạn số hạt, giữ tín hiệu phao rõ ở cả hai cấu hình. Khi WebGL thiếu, nền dự phòng vẫn cho phép điều khiển và chơi. Khi thay cảnh, nạp theo nhu cầu. Cache offline duy trì bộ tài sản cần để vào và chơi điểm đã tải. Cấu hình giảm chuyển động ưu tiên giữ thông tin quan trọng qua chữ, màu và trạng thái, đồng thời tắt rung.

## 6. Realtime và hosting

Chọn hồ, rồi chọn **Vào hồ cùng nhau** để mở cảnh có thể chơi và vào phòng đúng mã địa điểm. Mỗi người xuất hiện ở một điểm trên cùng bờ hồ, nhận tên, vị trí, động tác quăng và kéo của người khác. Máy chủ gửi điểm xuất hiện theo chỗ còn trống, đồng thời cả hai phía dùng chung phép đổi tọa độ. Rời hoặc đổi hồ loại người chơi khỏi cảnh cũ. Kết quả câu và bộ trang bị thuộc lượt riêng của mỗi người.

Người chơi vào phòng qua `/api/room-live` trên máy chủ NestJS có WebSocket. Web gửi thay đổi trạng thái/vị trí khoảng 7 lần/giây khi có di chuyển hoặc đang câu và heartbeat khoảng 7 giây. Máy chủ đẩy thay đổi sang người khác, gồm vào/rời, tên, avatar và chat. Cảnh nội suy vị trí giữa các bản cập nhật để giảm giật. Phòng hồ có 5 chỗ, phòng sảnh 40 chỗ. Phiên rỗi mất chỗ sau 25 giây. Chat giới hạn 160 ký tự và một tin/giây mỗi phiên. Các tọa độ, khoảng dây, tên, avatar và kích thước yêu cầu được kiểm tra trước khi cập nhật.

Bản web Vercel và Netlify có thể dùng API HTTP và Upstash Redis. HTTP cập nhật khoảng 2,5 giây khi ở trong phòng. Để bật WebSocket trên hosting, đặt `VITE_VAN_CAN_REALTIME_URL` trỏ đến máy chủ NestJS chạy dài hạn có TLS và khai báo origin web trên máy chủ. Client dùng HTTP và WebSocket của chính máy chủ đó, nên khi đổi cách kết nối vẫn ở cùng phòng. Khi mạng ngắt tạm thời, client tự thử kết nối lại. Khi cần mở rộng WebSocket sang nhiều instance, cần thêm đồng bộ trạng thái liên instance.

Vercel công bố WebSockets hỗ trợ chính thức ngày 20/10/2026. Giới hạn thời lượng Function vẫn áp dụng. Làm bản WebSocket chạy trực tiếp trên Vercel là một phương án triển khai riêng cần xác minh reconnect và trạng thái chia sẻ. Netlify Functions của repo dùng request/response. Phương án máy chủ WebSocket riêng chạy với cả hai nơi đặt frontend. [Vercel WebSockets GA](https://vercel.com/changelog/websocket-support-is-now-generally-available) · [Giới hạn thời lượng Function](https://vercel.com/docs/functions/configuring-functions/duration) · [Netlify Functions](https://docs.netlify.com/build/functions/overview/) · [Upstash REST](https://upstash.com/docs/redis/features/restapi)

Realtime hiện chia sẻ trạng thái hiện diện. Bắt cá, thể lực, XP, kỹ năng và xu lưu trên máy. Bảng xếp hạng, kinh tế cạnh tranh hoặc tiến trình nhiều thiết bị cần tài khoản, mô phỏng do máy chủ xác thực, sổ giao dịch và chống gửi trùng theo hướng v0.6. Phát hành chat công khai cần công cụ báo cáo, chặn và kiểm duyệt.

## 7. Lưu, nghiệm thu và thứ tự phát triển

Hồ sơ cá nhân và checkpoint ghi trong một bản lưu. Một bản sao hỗ trợ phục hồi. Bản tab cũ yêu cầu tải lại khi thấy hồ sơ đã đổi. **Cài đặt → Nhập hồ sơ Unity** cho xem trước rồi xác nhận chuyển XP, xu, kho, cần và thể lực. Lượt Unity đang dở tiếp tục ở Unity. Nhập tiến trình giữ tên/ảnh đại diện đã chọn trên web.

| Nhóm | Điều kiện nghiệm thu |
|---|---|
| Định danh | Lần đầu yêu cầu tên và ảnh đại diện. Thử tên tiếng Việt dấu tổ hợp, tên quá ngắn/dài, tải lại và sửa tên trong Settings. Hai người chơi thấy đúng tên và ảnh của nhau. |
| Bố cục HUD | Mở Ao Yên Bình ở 844×390 và 667×375. Kiểm cần tròn ở dưới trái, một nút tròn dưới phải đổi giữa Quăng cần và Thu cần, cung kỹ năng và bổ trợ cạnh cụm. Đổi pha giữ nguyên tâm và kích thước nút chính. Các nút nằm trong vùng an toàn, vùng chạm tách nhau và phao vẫn đọc được ở giữa cảnh. |
| Điều khiển | Thử cần điều hướng cảm ứng và WASD/mũi tên trước khi quăng. Khi kéo, giữ Thu bằng một ngón rồi đổi hướng hoặc dùng kỹ năng bằng ngón khác. Thử giật đúng/trễ, kéo sai hướng, đứt dây, thắng và Thu sớm. Thu sớm giữ đúng 6 thể lực. Chuyển tab khi đang giữ phải nhả dây, tạm dừng và yêu cầu xác nhận tiếp tục. |
| Kỹ năng và kho | Thử dưới mốc, tại mốc, mua khi thiếu/đủ xu, nâng đúng một hạng, đổi bộ bổ trợ cho lượt kế, giữ cấu hình khi tải lại. Mỗi cần hiện rõ ảnh và nhãn đúng. Cá đã bán vẫn giữ trạng thái đã khám phá. |
| Đồ họa | Kiểm cảnh câu khác sảnh và nhận ra từng hồ qua bờ, nước và nền. Thử mặc định và giảm chuyển động ở màn ngang, dọc và desktop. Đo mục tiêu 30 FPS trên iPhone Safari và Android Chrome thật. Khi mất WebGL hoặc tắt âm thanh và rung, các trạng thái chờ, cắn, căng dây và kết quả vẫn đọc được. |
| Mạng và build | Hai phiên nhận di chuyển, chat, vào/rời qua WebSocket. Thử fallback HTTP và rớt mạng trong lượt cá nhân. Cài sạch Node 22, chạy `npm test` và `npm run build`. Kiểm môi trường Upstash thật trước khi phát hành phòng rộng. |

Thứ tự triển khai tiếp theo là duyệt bản điều khiển Ao Yên Bình trên thiết bị thật, thay model gốc cho bộ tài sản mẫu, đo và mở rộng sáu địa điểm, sau đó quyết định về thuê máy chủ hoặc đồng bộ kinh tế. Xem [README](README.md) để chạy local và thiết lập hosting.
