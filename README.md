# Câu Cá Vạn Cân

Prototype game câu cá 3D màn hình ngang, chơi offline và có phòng câu online thử nghiệm. Xem [đặc tả v0.5](SPEC.md) để biết phạm vi bản phát hành, dữ liệu cân bằng và tiêu chí nghiệm thu.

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

- Nhấn **Quăng cần** khi kim ở gần giữa thanh để đưa mồi xa hơn. Khoảng cách tính bằng mét và phụ thuộc vào cần đang dùng. Phạm vi gần/xa được chọn ở màn chuẩn bị.
- Khi phao chìm, nhấn **Giật cần**. Giữ **Kéo dây** để làm cá mất sức, nhả khi dây quá căng và kéo trái/phải theo ba tín hiệu. Kéo sai hướng làm dây căng thêm. Khi thanh đỏ về 0, cá lên bờ.
- Mỗi lượt có một lần dùng **Giật mạnh** để trừ sức cá, **Hãm cá** để giảm lực phản kháng trong 3 giây và **Xả cước** để giảm căng dây. Trên máy tính, dùng Space để giật/giữ kéo, A/D hoặc mũi tên để đổi hướng và 1/2/3 để dùng kỹ năng.
- Bấm **Điểm danh** ở sảnh để nhận 250 xu mỗi ngày theo giờ Việt Nam. Ngày đã nhận và số dư lưu cùng hồ sơ trên máy.

## Chơi chung trong hồ

Chạy máy chủ thử nghiệm bằng Python 3 từ thư mục dự án.

```sh
python3 server/lake.py
```

Trong màn câu, chọn **Hồ online**, nhập `127.0.0.1` và chọn **Vào hồ**. Để thử từ thiết bị khác trong cùng mạng, chạy `python3 server/lake.py --host 0.0.0.0` rồi nhập IP nội mạng của máy chủ. Cả hai người cần chọn cùng điểm câu và kết nối cổng TCP 8765. Mỗi điểm có một phòng tối đa 5 tay câu, vào chỗ tự động và có chat riêng. Hồ sơ, xu và kết quả câu vẫn lưu trên từng máy. Máy chủ hiện dành cho thử nghiệm localhost hoặc mạng riêng.
