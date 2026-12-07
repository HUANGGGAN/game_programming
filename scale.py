import os
import sys
from PIL import Image

# 支援的圖片格式
valid_extensions = (".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp")


def main():
    if len(sys.argv) != 4:
        print(f"用法：python3 {sys.argv[0]} <input_dir> <output_dir> <target_long_side>")
        print(f"範例：python3 {sys.argv[0]} v4 v4_512 512")
        sys.exit(1)

    input_dir = sys.argv[1]
    output_dir = sys.argv[2]

    try:
        target_long_side = int(sys.argv[3])
        if target_long_side <= 0:
            raise ValueError
    except ValueError:
        print("❌ 錯誤：<target_long_side> 必須是正整數。")
        sys.exit(1)

    if not os.path.exists(input_dir):
        print(f"❌ 錯誤：找不到輸入資料夾 '{input_dir}'，請確認路徑是否正確。")
        sys.exit(1)

    # 自動建立輸出資料夾
    os.makedirs(output_dir, exist_ok=True)

    count = 0
    for filename in sorted(os.listdir(input_dir)):
        if filename.lower().endswith(valid_extensions):
            input_path = os.path.join(input_dir, filename)
            # 統一輸出為 .png 以確保透明背景不會遺失
            base_name, _ = os.path.splitext(filename)
            output_filename = f"{base_name}.png"
            output_path = os.path.join(output_dir, output_filename)

            try:
                with Image.open(input_path) as img:
                    # 轉換為 RGBA 模式以確保透明背景（Alpha 通道）被完整保留
                    img = img.convert("RGBA")

                    width, height = img.size

                    # 計算等比例縮放尺寸（以較長邊為 target_long_side）
                    if width >= height:
                        new_width = target_long_side
                        new_height = max(1, int(height * (target_long_side / width)))
                    else:
                        new_height = target_long_side
                        new_width = max(1, int(width * (target_long_side / height)))

                    # 關鍵：使用 Image.NEAREST (鄰近取樣) 縮放，避免像素圖變模糊
                    resized_img = img.resize((new_width, new_height), Image.NEAREST)

                    # 儲存為 PNG 格式
                    resized_img.save(output_path, "PNG")
                    print(f"✅ 已縮放: {filename} ({width}x{height} -> {new_width}x{new_height})")
                    count += 1

            except Exception as e:
                print(f"⚠️ 處理檔案 {filename} 時發生錯誤: {e}")

    print(f"\n🎉 全部完成！共成功處理 {count} 張圖片，已儲存至 '{output_dir}' 資料夾。")


if __name__ == "__main__":
    main()
