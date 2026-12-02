# Câu Cá Vạn Cân

Game câu cá 3D với sáu điểm câu, tiến trình lưu trên thiết bị và phòng online thử nghiệm. Bản web dùng Three.js và NestJS. [Đặc tả web v0.8](SPEC-WEB.md) mô tả màn hình, gameplay, lưu hồ sơ và API.

## Chạy bản web

Cài Node.js 22 và chạy từ gốc repo.

```sh
npm ci
npm run dev
```

Mở [http://localhost:5173](http://localhost:5173). Chơi cá nhân dùng ngay. Để thử phòng sảnh/hồ online và chat, chạy `npm run dev:api` trong cửa sổ dòng lệnh thứ hai. Vite chuyển WebSocket `/api/room-live` và HTTP `/api/room` đến API web ở cổng 8780, dùng được đồng thời với máy chủ APK. Tắt các biến Redis khi thử WebSocket local để hồ dùng bộ nhớ của máy chủ.

Vào **Cài đặt → Nhập hồ sơ Unity** để chọn `profile.json`, xem trước và sao chép tiến trình từ Unity. Lượt đang câu trong tệp Unity sẽ kết thúc ở bản Unity. Trình duyệt duy trì bản lưu riêng theo tên miền.

`npm test` kiểm tra luật câu, nhập bản lưu, giao thức APK và API phòng web. `npm run build` tạo `web/dist` và biên dịch API NestJS. Dùng `npm run preview -w web` để kiểm tra bản tĩnh tại [http://localhost:4173](http://localhost:4173), gồm tính năng cache chơi offline sau lần tải đầu.

## Triển khai web

Kết nối repo ở **thư mục gốc** với một trong hai nền tảng. Cả hai xuất game ở `web/dist` và phục vụ API cùng tên miền.

| Nền tảng | Cấu hình repo | Runtime |
|---|---|---|
| Vercel | [vercel.json](vercel.json) dựng Vite. Function `api/room.js` dùng lệnh `vercel-build` để biên dịch NestJS trước khi đóng gói. | Chọn Node.js 22 trong Project Settings. |
| Netlify | [netlify.toml](netlify.toml) khai báo build, thư mục xuất và ánh xạ `/api/room` vào Netlify Function. | Cấu hình Node.js 22 theo repo. |

Để bật phòng online, tạo Redis có REST API trên Upstash, rồi đặt `UPSTASH_REDIS_REST_URL` và `UPSTASH_REDIS_REST_TOKEN` trong biến môi trường chạy Functions. Đặt lại bản triển khai sau khi thêm cấu hình. Hai biến chỉ phục vụ backend. Nếu chưa bật Redis thì có thể phát hành bản chơi cá nhân, còn panel phòng sẽ báo trạng thái. [Vercel và Vite](https://vercel.com/docs/frameworks/frontend/vite) · [Netlify và Express](https://docs.netlify.com/build/frameworks/framework-setup-guides/express/) · [Upstash REST](https://upstash.com/docs/redis/features/restapi)

Để chạy WebSocket trên hosting, chạy NestJS trên một máy chủ Node dài hạn với `npm run dev:api`, cấu hình `VAN_CAN_WEB_HOST=0.0.0.0` khi môi trường cần truy cập ngoài tiến trình và khai báo `VAN_CAN_WEB_ALLOWED_ORIGIN` với URL frontend. Đặt `VITE_VAN_CAN_REALTIME_URL=wss://<máy-chủ>/api/room-live` khi dựng frontend. Cùng máy chủ đó cần phục vụ cả `/api/room` qua HTTPS để client dùng chung phòng khi chuyển giữa WebSocket và HTTP.

Để chơi chung, mỗi người vào cùng URL của bản web, chọn cùng điểm câu rồi chọn **Vào hồ cùng nhau**. Để kiểm trên một máy, dùng hai hồ sơ trình duyệt riêng. Hai máy khác nhau cần dùng địa chỉ của cùng máy chủ; `127.0.0.1` của mỗi máy trỏ về máy đó.

## Chạy trong Unity

1. Thêm thư mục repo vào Unity Hub và mở bằng Unity 2022.3.47f1. Prototype dùng mesh 3D, Built-in Render Pipeline, IMGUI và Input Manager. Đích phát hành theo spec là Unity 6 LTS, URP 3D, uGUI, TextMesh Pro và Input System.
2. Mở `Assets/Fishing/Scenes/Bootstrap.unity` và nhấn **Play**.
3. Chọn **Đi câu cá → Ao Yên Bình → Vào điểm câu → Quăng cần**. Bấm **Giật cần** khi phao báo cá cắn. Giữ nút kéo để thu dây và nhả để giảm độ căng. Thao tác đổi hướng và phím kỹ năng được liệt kê ở mục Quăng cần, kéo cá và điểm danh.
4. Bán cá trong **Kho cá** để lấy xu, mua cần và nâng cấp nhân vật. Các điểm sau mở khi cấp hồ sơ đạt 5, 10, 15, 20 và 25.

Sáu địa điểm và 24 loài có sẵn trên thiết bị. Sau khi Unity đã mở/import project, prototype có thể chơi mà không cần đăng nhập hoặc kết nối mạng. Hồ sơ, kho, xu và checkpoint lượt nằm cùng tệp `profile.json` ở `Application.persistentDataPath`. Tùy chọn nghe và rung lưu riêng. Khi mở lại app hoặc trở về sau mất focus, người chơi phải chọn **Tiếp tục** để chạy lại đồng hồ lượt.

## Kiểm tra và build

- Chạy `./scripts/test-core.sh` với Mono (`mcs` và `mono`) để kiểm tra luật câu, tiến trình, phục hồi lượt và giao dịch.
- Unity Editor cần license hợp lệ để import, mở Play Mode hoặc build. Đường dẫn mặc định của build macOS là `Build/VanCan.app`.

```sh
/Applications/Unity/Hub/Editor/2022.3.47f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod VanCan.Editor.PrototypeTools.BuildMac -logFile -
```

Prototype dùng một nhân vật có thể nâng cấp, sáu cần thường, hai cần sưu tầm và hồ sơ JSON ghi theo bản chụp nguyên tử. Bản phát hành còn cần catalog định danh ổn định, migration, lịch sử ví, nhân vật bổ sung và kiểm thử lưu/phục hồi trên Android/iOS.

### APK Android

Với Unity CLI, Unity 2022.3.47f1 và Android Build Support, chạy từ thư mục gốc của repo.

```sh
mkdir -p Build/Android Logs
unity build "$PWD" --target Android \
  --execute-method VanCan.Editor.PrototypeTools.BuildAndroid \
  --android-export-type apk --output "$PWD/Build/Android/VanCan.apk" \
  --log-file "$PWD/Logs/android-build.log"
```

APK thử nghiệm dùng ARM64 và hỗ trợ Android 6.0 trở lên.

## Quăng cần, kéo cá và điểm danh

- Di chuyển dọc bờ bằng joystick hoặc WASD. Nhấn **Quăng cần** để hiện thanh lực, rồi nhấn **Ném mồi** khi kim vào vùng vàng để đưa mồi xa hơn và tăng cơ hội gặp cá to sau lượt hướng dẫn. Khoảng cách tính bằng mét và phụ thuộc vào cần đang dùng. Phạm vi gần/xa được chọn ở màn chuẩn bị.
- Khi phao chìm, nhấn **Giật cần**. Giữ **Kéo dây** để làm cá mất sức, nhả khi dây quá căng và kéo trái/phải theo tín hiệu để làm cá mất sức nhanh hơn. Kéo sai hướng làm dây căng thêm. Khi sức cá giảm, cá tiến về bờ theo cùng tỷ lệ. Khi cả hai về 0, cá lên bờ.
- Mỗi lượt có một lần dùng **Giật mạnh** để trừ sức cá, **Hãm cá** để giảm lực phản kháng trong 3 giây và **Xả cước** để giảm căng dây. Trên máy tính, dùng Space để giật/giữ kéo, A/D hoặc mũi tên để đổi hướng và 1/2/3 để dùng kỹ năng.
- Bấm **Điểm danh** ở sảnh để nhận 250 xu mỗi ngày theo giờ Việt Nam. Ngày đã nhận và số dư lưu cùng hồ sơ trên máy.

## Chơi chung trong hồ từ APK

Xem [đặc tả di trú NestJS](SPEC-NESTJS.md) để biết hợp đồng phòng, thiết kế dữ liệu và kế hoạch chuyển đổi.

Chạy từ thư mục `server/` với Node.js 22.

```sh
npm ci
npm test
npm start
```

NestJS mặc định lắng nghe trên `127.0.0.1`, TCP 8765, HTTP/WebSocket 8766. `GET /health` kiểm tra dịch vụ. Trong Unity trên máy chủ, chọn **Hồ online**, nhập `127.0.0.1` và chọn **Vào hồ**. Để thử từ thiết bị khác cùng mạng riêng, chạy `LAKE_HOST=0.0.0.0 npm start` rồi nhập IP nội mạng của máy chủ trong game. Cả hai người cần chọn cùng điểm câu. Mỗi hồ có tối đa 5 tay câu, đồng bộ vị trí ven bờ và có chat riêng. **Tin nhắn** ở sảnh mở phòng chat chung. Hồ sơ, xu và kết quả câu lưu trên thiết bị.

Trong môi trường thử nghiệm qua TLS, reverse proxy chuyển `/lake` tới `http://127.0.0.1:8766/lake` và chuyển header WebSocket upgrade. Đặt `LAKE_DISABLE_TCP=1` khi chỉ cần WebSocket. Dùng địa chỉ `wss://<máy-chủ>/lake` trong game. Có thể đổi cổng bằng `LAKE_HTTP_PORT` hoặc `LAKE_TCP_PORT`. Phòng preview chưa có tài khoản và kiểm duyệt chat.

### Máy chủ Python dự phòng

Dùng bản Python khi cần đối chiếu giao thức hoặc quay lui. Khi thử WebSocket, gateway dùng tệp phụ thuộc riêng.

```sh
python3 -m pip install -r server/requirements.txt
python3 server/lake.py
# Chạy ở terminal thứ hai
python3 server/websocket_gateway.py
```

Reverse proxy chuyển `/lake` tới `http://127.0.0.1:8766/lake`. Dùng `/health` để kiểm tra gateway. Trong ứng dụng, nhập `wss://<máy-chủ>/lake` ở **Hồ online** hoặc **Tin nhắn**. Có thể đặt địa chỉ mặc định lúc build bằng tệp văn bản `Assets/Fishing/Resources/LakeEndpoint.txt`. Người chơi vẫn lưu hồ sơ và tiền trên thiết bị.
