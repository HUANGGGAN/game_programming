import os
from PIL import Image

# 設定資料夾路徑
input_dir = "v"              # 來源資料夾（放 4800x4800 圖片的資料夾）
output_dir = "v_trimmed"     # 輸出資料夾
padding = 0                   # 裁切後要在四周保留的額外透明像素寬度（0 代表完全貼齊邊緣）

# 支援的圖片格式
valid_extensions = (".png", ".webp", ".gif", ".bmp", ".tiff")

os.makedirs(output_dir, exist_ok=True)

if not os.path.exists(input_dir):
    print(f"❌ 錯誤：找不到輸入資料夾 '{input_dir}'")
else:
    count = 0
    for filename in os.listdir(input_dir):
        if filename.lower().endswith(valid_extensions):
            input_path = os.path.join(input_dir, filename)
            base_name, _ = os.path.splitext(filename)
            output_path = os.path.join(output_dir, f"{base_name}.png")

            try:
                with Image.open(input_path) as img:
                    # 確保轉換為 RGBA 模式以讀取 Alpha 透明通道
                    img = img.convert("RGBA")
                    orig_w, orig_h = img.size

                    # 取得所有非完全透明像素 (Alpha > 0) 的外接矩形座標 (left, upper, right, lower)
                    bbox = img.getbbox()

                    if bbox:
                        left, upper, right, lower = bbox

                        # 加上自訂留白邊距，並確保不超出原圖邊界
                        left = max(0, left - padding)
                        upper = max(0, upper - padding)
                        right = min(orig_w, right + padding)
                        lower = min(orig_h, lower + padding)

                        # 執行裁切
                        trimmed_img = img.crop((left, upper, right, lower))
                        trimmed_img.save(output_path, "PNG")

                        new_w, new_h = trimmed_img.size
                        print(f"✅ 已裁切: {filename} ({orig_w}x{orig_h} -> {new_w}x{new_h})")
                        count += 1
                    else:
                        print(f"⚠️ 跳過全透明圖片: {filename}")

            except Exception as e:
                print(f"❌ 處理 {filename} 時發生錯誤: {e}")

    print(f"\n🎉 全部完成！共裁切 {count} 張圖片，已儲存至 '{output_dir}' 資料夾。")
