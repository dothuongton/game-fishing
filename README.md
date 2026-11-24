# Câu Cá Vạn Cân

Prototype chơi đơn offline của game câu cá 2D màn hình ngang. Xem [đặc tả v0.4](SPEC.md) để biết phạm vi bản phát hành, dữ liệu cân bằng và tiêu chí nghiệm thu.

## Chạy trong Unity

1. Thêm thư mục repo vào Unity Hub và mở bằng Unity 2022.3.47f1. Prototype dùng IMGUI, Input Manager và đồ họa tạo tại chỗ. Đích phát hành theo spec là Unity 6 LTS, URP 2D, uGUI, TextMesh Pro và Input System.
2. Mở `Assets/Fishing/Scenes/Bootstrap.unity` và nhấn **Play**.
3. Chọn **Đi câu cá → Ao Yên Bình → Vào điểm câu → Thả câu**. Bấm **Giật cần** khi phao báo cá cắn. Giữ nút kéo để thu dây và nhả để giảm độ căng. Trên máy tính dùng Space để giật hoặc giữ, E để dùng kỹ năng.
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

Prototype dùng một nhân vật có thể nâng cấp, sáu cần thường và hồ sơ JSON ghi theo bản chụp nguyên tử. Bản phát hành còn cần catalog định danh ổn định, migration, lịch sử ví, cần sưu tầm, nhân vật bổ sung và kiểm thử lưu/phục hồi trên Android/iOS.
