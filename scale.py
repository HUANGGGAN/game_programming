import os
from PIL import Image

# 設定資料夾路徑
input_dir = "v6"          # 來源資料夾
output_dir = "v6_512"     # 輸出資料夾

# 目標長邊尺寸
target_long_side = 512

# 支援的圖片格式
valid_extensions = (".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp")

# 自動建立輸出資料夾
os.makedirs(output_dir, exist_ok=True)

if not os.path.exists(input_dir):
    print(f"❌ 錯誤：找不到輸入資料夾 '{input_dir}'，請確認路徑是否正確。")
else:
    count = 0
    for filename in os.listdir(input_dir):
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
                    
                    # 計算等比例縮放尺寸（以較長邊為 512）
                    if width >= height:
                        new_width = target_long_side
                        new_height = int(height * (target_long_side / width))
                    else:
                        new_height = target_long_side
                        new_width = int(width * (target_long_side / height))
                    
                    # 關鍵：使用 Image.NEAREST (鄰近取樣) 放大，避免像素圖變模糊
                    resized_img = img.resize((new_width, new_height), Image.NEAREST)
                    
                    # 儲存為 PNG 格式
                    resized_img.save(output_path, "PNG")
                    print(f"✅ 已放大: {filename} ({width}x{height} -> {new_width}x{new_height})")
                    count += 1
                    
            except Exception as e:
                print(f"⚠️ 處理檔案 {filename} 時發生錯誤: {e}")
                
    print(f"\n🎉 全部完成！共成功處理 {count} 張圖片，已儲存至 '{output_dir}' 資料夾。")
