import sys
from PIL import Image

def main():
    # Check if correct number of arguments are provided
    if len(sys.argv) != 4:
        print("Usage: python3 rotate.py <input.png> <output.png> <degrees>")
        sys.exit(1)

    input_path = sys.argv[1]
    output_path = sys.argv[2]
    
    try:
        degrees = float(sys.argv[3])
    except ValueError:
        print("Error: Degrees must be a valid number.")
        sys.exit(1)

    # Open image and ensure RGBA mode for transparency
    try:
        img = Image.open(input_path).convert("RGBA")
    except FileNotFoundError:
        print(f"Error: File '{input_path}' not found.")
        sys.exit(1)

    # Rotate with smooth resampling, canvas expansion, and transparent padding
    rotated_img = img.rotate(degrees, resample=Image.Resampling.BICUBIC, expand=True, fillcolor=(0, 0, 0, 0))

    # Save output
    rotated_img.save(output_path, "PNG")
    print(f"Successfully rotated '{input_path}' by {degrees} degrees into '{output_path}'.")

if __name__ == "__main__":
    main()
